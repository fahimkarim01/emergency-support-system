using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Data.Seed;

public sealed class ActivityGenerator(AppDbContext db, UserManager<AppUser> users)
{
    private const int HistoryDays = 60;
    private const int KeepDays = 75;
    private const double AverageDaily = 32;
    private static readonly int[] HourWeights = [1, 1, 1, 1, 2, 2, 3, 5, 7, 8, 7, 6, 6, 6, 6, 7, 8, 9, 10, 10, 9, 7, 4, 2];
    private static readonly IncidentStatus[] Finished = [IncidentStatus.Closed, IncidentStatus.Rejected, IncidentStatus.Cancelled];

    private sealed class World
    {
        public List<AppUser> Operators = [];
        public List<AppUser> Citizens = [];
        public AppUser? DemoCitizen;
        public List<ResponderProfile> Responders = [];
        public Dictionary<int, string> UnitOf = [];
        public HashSet<int> Busy = [];
        public HashSet<int> LiveResponders = [];
        public DateTime Now;
    }

    public async Task EnsureAsync(CancellationToken ct = default)
    {
        var people = SampleData.People();
        var existing = (await db.Users.Where(u => u.IsSample).Select(u => u.Email!).ToListAsync(ct)).ToHashSet();
        if (existing.Count >= people.Count) return;
        var fresh = existing.Count == 0;
        if (fresh) await WipeAsync(ct);
        foreach (var p in people)
        {
            if (existing.Contains(p.Email)) continue;
            var user = new AppUser
            {
                UserName = p.Email, Email = p.Email, EmailConfirmed = true, FullName = p.Name, PhoneNumber = p.Phone, Address = p.Address,
                IsActive = true, IsSample = true, CreatedAtUtc = DateTime.UtcNow.AddDays(-Random.Shared.Next(20, 160))
            };
            var created = await users.CreateAsync(user);
            if (!created.Succeeded) throw new InvalidOperationException("Could not create " + p.Email);
            await users.AddToRoleAsync(user, p.Role);
            await users.SetLockoutEnabledAsync(user, false);
            if (p.Unit is { } unit)
            {
                db.ResponderProfiles.Add(new ResponderProfile
                {
                    UserId = user.Id, Unit = unit, Availability = ResponderAvailability.Available, LastLatitude = p.Lat, LastLongitude = p.Lon, LastLocationAtUtc = DateTime.UtcNow
                });
            }
        }
        await db.SaveChangesAsync(ct);
        if (fresh) await SeedAuditAsync(ct);
    }

    private async Task WipeAsync(CancellationToken ct)
    {
        await db.Notifications.ExecuteDeleteAsync(ct);
        await db.Feedback.ExecuteDeleteAsync(ct);
        await db.Assignments.ExecuteDeleteAsync(ct);
        await db.IncidentEvents.ExecuteDeleteAsync(ct);
        await db.Incidents.ExecuteDeleteAsync(ct);
        await db.AuditLogs.ExecuteDeleteAsync(ct);
        var old = await db.Users.Where(u => u.Email!.EndsWith("@demo.example")).ToListAsync(ct);
        foreach (var u in old)
        {
            await db.ResponderProfiles.Where(r => r.UserId == u.Id).ExecuteDeleteAsync(ct);
            await users.DeleteAsync(u);
        }
    }

    private async Task SeedAuditAsync(CancellationToken ct)
    {
        var admin = await users.FindByEmailAsync(SampleAccounts.AdminEmail);
        var staff = await db.Users.Where(u => u.IsSample && !db.Roles.Any(r => r.Name == Roles.Citizen && db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == r.Id))).ToListAsync(ct);
        var rng = new Random(11);
        var now = DateTime.UtcNow;
        foreach (var u in staff.Take(14))
            db.AuditLogs.Add(new AuditLog { ActorId = admin!.Id, Action = "StaffCreated", Details = u.Email, AtUtc = now.AddDays(-rng.Next(20, 90)).AddMinutes(rng.Next(600)) });
        for (var i = 0; i < 6; i++)
            db.AuditLogs.Add(new AuditLog { ActorId = admin!.Id, Action = i % 3 == 0 ? "PasswordReset" : "RoleChanged", Details = staff[rng.Next(staff.Count)].Email, AtUtc = now.AddDays(-rng.Next(1, 40)).AddMinutes(rng.Next(600)) });
        await db.SaveChangesAsync(ct);
    }

    private async Task<World> LoadWorldAsync(DateTime now, CancellationToken ct)
    {
        var w = new World { Now = now };
        var roleIds = await db.Roles.ToDictionaryAsync(r => r.Name!, r => r.Id, ct);
        var sample = await db.Users.Where(u => u.IsSample && u.IsActive).ToListAsync(ct);
        var ops = await db.UserRoles.Where(ur => ur.RoleId == roleIds[Roles.Operator]).Select(ur => ur.UserId).ToListAsync(ct);
        var cits = await db.UserRoles.Where(ur => ur.RoleId == roleIds[Roles.Citizen]).Select(ur => ur.UserId).ToListAsync(ct);
        w.Operators = sample.Where(u => ops.Contains(u.Id)).OrderBy(u => u.Id).ToList();
        w.Citizens = sample.Where(u => cits.Contains(u.Id) && u.Email != SampleAccounts.CitizenEmail).OrderBy(u => u.Id).ToList();
        w.DemoCitizen = sample.FirstOrDefault(u => u.Email == SampleAccounts.CitizenEmail);
        w.Responders = await db.ResponderProfiles.Include(r => r.User).Where(r => r.User.IsSample && r.User.IsActive).OrderBy(r => r.Id).ToListAsync(ct);
        w.LiveResponders = w.Responders.Where(r => r.User.Email == SampleAccounts.ResponderEmail).Select(r => r.Id).ToHashSet();
        var active = Assignment.ActiveStatuses;
        w.Busy = (await db.Assignments.Where(a => active.Contains(a.Status)).Select(a => a.ResponderId).ToListAsync(ct)).ToHashSet();
        return w;
    }

    public async Task<int> TickAsync(DateTime now, bool visitorsActive, CancellationToken ct = default)
    {
        await EnsureAsync(ct);
        var w = await LoadWorldAsync(now, ct);
        var last = await db.Incidents.Where(i => i.Reporter.IsSample).MaxAsync(i => (DateTime?)i.CreatedAtUtc, ct);
        var from = last is null ? now.AddDays(-HistoryDays) : last.Value;
        if (last is not null && now - from > TimeSpan.FromDays(14)) from = now.AddDays(-14);
        codes = (await db.Incidents.Where(i => i.CreatedAtUtc >= from.AddDays(-2)).Select(i => i.ReferenceCode).ToListAsync(ct)).ToHashSet();
        var rng = new Random(HashCode.Combine(now.Ticks, 7));
        var created = new List<Incident>();

        for (var slice = new DateTime(from.Year, from.Month, from.Day, from.Hour, 0, 0, DateTimeKind.Utc); slice < now; slice = slice.AddHours(1))
        {
            var localHour = (slice.Hour + 6) % 24;
            var dow = slice.AddHours(6).DayOfWeek;
            var dayFactor = dow == DayOfWeek.Friday ? 0.8 : dow == DayOfWeek.Saturday ? 0.9 : 1.0;
            var growth = 0.85 + 0.15 * (slice - now.AddDays(-HistoryDays)).TotalDays / HistoryDays;
            var mean = AverageDaily * dayFactor * Math.Max(0.6, growth) * HourWeights[localHour] / HourWeights.Sum();
            for (var n = Poisson(mean, rng); n > 0; n--)
            {
                var at = slice.AddMinutes(rng.NextDouble() * 60).AddSeconds(rng.Next(60));
                if (at <= from || at > now) continue;
                created.Add(NewIncident(w, at, rng));
            }
        }

        var waiting = await db.Incidents.CountAsync(i => i.Reporter.IsSample && (i.Status == IncidentStatus.Submitted || i.Status == IncidentStatus.Triaged) && i.CreatedAtUtc > now.AddHours(-2), ct)
                      + created.Count(i => i.CreatedAtUtc > now.AddMinutes(-30));
        var floor = visitorsActive ? 4 : 2;
        for (var k = waiting; k < floor; k++)
            created.Add(NewIncident(w, now.AddSeconds(-rng.Next(20, 240)), rng));

        fresh = created.Select(i => i.ReferenceCode).ToHashSet();
        foreach (var i in created.OrderBy(i => i.CreatedAtUtc))
        {
            db.Incidents.Add(i);
            Step(i, w, rng, visitorsActive);
            if (i.Status is IncidentStatus.Resolved or IncidentStatus.Closed) MaybeFeedback(i, now);
        }

        var open = await db.Incidents.Include(i => i.Events).Include(i => i.Assignments).ThenInclude(a => a.Responder).ThenInclude(r => r.User)
            .Include(i => i.Feedback).Include(i => i.Reporter)
            .Where(i => i.Reporter.IsSample && !Finished.Contains(i.Status) && i.CreatedAtUtc > now.AddDays(-3)).AsSplitQuery().ToListAsync(ct);
        foreach (var i in open.Where(i => !(i.Reporter.Email == SampleAccounts.CitizenEmail && i.CreatedAtUtc > now.AddMinutes(-40))
                         && !(i.Assignments.Any(a => w.LiveResponders.Contains(a.ResponderId)) && i.CreatedAtUtc > now.AddMinutes(-40))).OrderBy(i => i.CreatedAtUtc))
            Step(i, w, rng, visitorsActive);

        var unrated = await db.Incidents.Include(i => i.Events).Include(i => i.Reporter)
            .Where(i => i.Reporter.IsSample && (i.Status == IncidentStatus.Resolved || i.Status == IncidentStatus.Closed) && i.Feedback == null && i.ResolvedAtUtc > now.AddDays(-3)).ToListAsync(ct);
        foreach (var i in unrated) MaybeFeedback(i, now);

        if (visitorsActive) await OfferToLiveResponderAsync(w, rng, ct);

        await db.SaveChangesAsync(ct);
        await RefreshRespondersAsync(w, rng, ct);
        await PruneAsync(now, ct);
        return created.Count;
    }

    private async Task OfferToLiveResponderAsync(World w, Random rng, CancellationToken ct)
    {
        var live = w.Responders.FirstOrDefault(r => w.LiveResponders.Contains(r.Id));
        if (live is null || w.Busy.Contains(live.Id) || live.Availability == ResponderAvailability.OffDuty) return;
        var hasOffer = await db.Assignments.AnyAsync(a => a.ResponderId == live.Id && Assignment.ActiveStatuses.Contains(a.Status), ct);
        if (hasOffer) return;
        var op = w.Operators[0];
        var place = SampleData.Places.Where(p => p.Division == "Dhaka" && p.District == "Dhaka").OrderBy(_ => rng.Next()).First();
        var cat = rng.Next(3) == 0 ? IncidentCategory.Accident : IncidentCategory.Medical;
        var i = NewIncident(w, w.Now.AddMinutes(-3), rng, cat, place);
        db.Incidents.Add(i);
        i.Status = IncidentStatus.Triaged;
        var t = w.Now.AddMinutes(-1);
        i.AcknowledgedAtUtc ??= t;
        if (i.Events.All(e => e.Type != IncidentEventType.Triaged)) AddEvent(i, IncidentEventType.Triaged, t, IncidentStatus.Submitted, IncidentStatus.Triaged, op.Id, null);
        i.Assignments.Add(new Assignment { Responder = live, AssignedBy = op, Status = AssignmentStatus.Offered, OfferedAtUtc = t });
        AddEvent(i, IncidentEventType.Offered, t, null, null, op.Id, $"Offered to {live.User.FullName} ({live.Unit}).");
        db.Notifications.Add(new Notification { UserId = live.UserId, Incident = i, Message = $"New {i.Priority} {i.Category} assignment {i.ReferenceCode} is waiting for your response.", CreatedAtUtc = t });
        w.Busy.Add(live.Id);
    }

    private static int Poisson(double mean, Random rng)
    {
        var l = Math.Exp(-mean);
        var k = 0;
        var p = 1.0;
        do { k++; p *= rng.NextDouble(); } while (p > l);
        return k - 1;
    }

    private static T Weighted<T>(IEnumerable<(T Item, int Weight)> items, Random rng)
    {
        var list = items.ToList();
        var roll = rng.Next(list.Sum(i => i.Weight));
        foreach (var (item, weight) in list) { roll -= weight; if (roll < 0) return item; }
        return list[0].Item;
    }

    private Incident NewIncident(World w, DateTime at, Random rng, IncidentCategory? forced = null, Place? forcedPlace = null)
    {
        var category = forced ?? Weighted(SampleData.CategoryWeights.Select(kv => (kv.Key, kv.Value)), rng);
        var place = forcedPlace ?? Weighted(SampleData.Places.Select(p => (p, p.Weight)), rng);
        var reporter = w.DemoCitizen is not null && at < w.Now.AddHours(-3) && rng.Next(120) == 0 ? w.DemoCitizen : w.Citizens[rng.Next(w.Citizens.Count)];
        var danger = rng.Next(100) < (category is IncidentCategory.Fire or IncidentCategory.WaterRescue ? 70 : 38);
        var priority = PriorityAdvisor.Suggest(category, danger);
        if (rng.Next(100) < 20) priority = (IncidentPriority)Math.Clamp((int)priority + (rng.Next(2) == 0 ? -1 : 1), 0, 3);
        var texts = SampleData.Texts[category];
        string code;
        do { code = ReferenceCodes.New(at, rng); } while (!codes.Add(code));
        var inc = new Incident
        {
            ReferenceCode = code, Reporter = reporter, Category = category, Priority = priority, Status = IncidentStatus.Submitted, InDanger = danger,
            Description = texts[rng.Next(texts.Length)],
            Latitude = Math.Round(place.Lat + (rng.NextDouble() - 0.5) * 0.007, 6), Longitude = Math.Round(place.Lon + (rng.NextDouble() - 0.5) * 0.007, 6),
            AddressText = rng.Next(5) == 0 ? place.En : place.Bn, Division = Slug(place.Division), District = Slug(place.District), ContactPhone = reporter.PhoneNumber ?? "+8801711000000", CreatedAtUtc = at
        };
        AddEvent(inc, IncidentEventType.Submitted, at, null, IncidentStatus.Submitted, reporter.Id, null);
        return inc;
    }

    private static string Slug(string v) => v.ToLowerInvariant().Replace("'", "").Replace(" ", "-");

    private static void AddEvent(Incident i, IncidentEventType type, DateTime at, IncidentStatus? from, IncidentStatus? to, int? actor, string? note) =>
        i.Events.Add(new IncidentEvent { Type = type, AtUtc = at, FromStatus = from, ToStatus = to, ActorId = actor, Note = note });

    private static double Dur(Incident i, string stage, double min, double max)
    {
        var h = new Random(HashCode.Combine(i.ReferenceCode, stage));
        return min + h.NextDouble() * (max - min);
    }

    private static int Roll(Incident i, string key) => new Random(HashCode.Combine(i.ReferenceCode, key)).Next(100);

    private void Notify(World w, int userId, Incident i, string message, DateTime at)
    {
        if (w.Now - at > TimeSpan.FromHours(6)) return;
        db.Notifications.Add(new Notification { UserId = userId, Incident = i, Message = message, CreatedAtUtc = at, IsRead = w.Now - at > TimeSpan.FromMinutes(15) });
    }

    private void Step(Incident i, World w, Random rng, bool hold)
    {
        var now = w.Now;
        var op = w.Operators[Math.Abs(HashCode.Combine(i.ReferenceCode, "op")) % w.Operators.Count];
        for (var guard = 0; guard < 12; guard++)
        {
            var last = i.Events.Max(e => e.AtUtc);
            var assignment = i.Assignments.OrderByDescending(a => a.OfferedAtUtc).FirstOrDefault();
            switch (i.Status)
            {
                case IncidentStatus.Submitted:
                {
                    var outcome = Roll(i, "outcome");
                    var fast = i.Priority >= IncidentPriority.High ? 0.6 : 1.4;
                    var ack = Dur(i, "ack", 1, 7) * fast;
                    if (outcome < 5)
                    {
                        var due = i.CreatedAtUtc.AddMinutes(Dur(i, "cancel", 1.5, 5));
                        if (due > now) return;
                        i.Status = IncidentStatus.Cancelled;
                        AddEvent(i, IncidentEventType.Cancelled, due, IncidentStatus.Submitted, IncidentStatus.Cancelled, i.ReporterId, null);
                        foreach (var o in w.Operators) Notify(w, o.Id, i, $"{i.ReferenceCode} was cancelled by the reporter.", due);
                        return;
                    }
                    var at = i.CreatedAtUtc.AddMinutes(ack);
                    if (hold && now - i.CreatedAtUtc < TimeSpan.FromMinutes(30)) { NotifyNew(i, w); return; }
                    if (at > now) { NotifyNew(i, w); return; }
                    NotifyNew(i, w);
                    i.AcknowledgedAtUtc = at;
                    if (outcome < 12)
                    {
                        var reason = SampleData.RejectReasons[Math.Abs(HashCode.Combine(i.ReferenceCode, "rr")) % SampleData.RejectReasons.Length];
                        i.Status = IncidentStatus.Rejected;
                        AddEvent(i, IncidentEventType.Rejected, at, IncidentStatus.Submitted, IncidentStatus.Rejected, op.Id, reason);
                        Notify(w, i.ReporterId, i, $"Your request {i.ReferenceCode} was closed: {reason} If this is wrong, please report again or call your local emergency number.", at);
                        return;
                    }
                    i.Status = IncidentStatus.Triaged;
                    AddEvent(i, IncidentEventType.Triaged, at, IncidentStatus.Submitted, IncidentStatus.Triaged, op.Id, null);
                    Notify(w, i.ReporterId, i, $"Your request {i.ReferenceCode} was reviewed by an operator and is being coordinated.", at);
                    break;
                }
                case IncidentStatus.Triaged:
                {
                    if (assignment is null || assignment.Status is AssignmentStatus.Cancelled or AssignmentStatus.Declined)
                    {
                        var at = last.AddMinutes(Dur(i, "offer" + i.Assignments.Count, 0.5, 2.5));
                        if (at > now) return;
                        var pick = PickResponder(i, w, rng, at);
                        if (pick is null) return;
                        i.Assignments.Add(new Assignment { Responder = pick, AssignedBy = op, Status = AssignmentStatus.Offered, OfferedAtUtc = at });
                        AddEvent(i, IncidentEventType.Offered, at, null, null, op.Id, $"Offered to {pick.User.FullName} ({pick.Unit}).");
                        Notify(w, pick.UserId, i, $"New {i.Priority} {i.Category} assignment {i.ReferenceCode} is waiting for your response.", at);
                        if (now - at < TimeSpan.FromHours(3)) w.Busy.Add(pick.Id);
                        break;
                    }
                    if (assignment.Status == AssignmentStatus.Offered)
                    {
                        var live = w.LiveResponders.Contains(assignment.ResponderId) && now - assignment.OfferedAtUtc < TimeSpan.FromHours(3);
                        var wait = Dur(i, "accept" + i.Assignments.Count, 1, 6);
                        if (live && now - assignment.OfferedAtUtc < TimeSpan.FromMinutes(25)) return;
                        var at = assignment.OfferedAtUtc.AddMinutes(live ? 26 : wait);
                        if (at > now) return;
                        if (Roll(i, "decline" + i.Assignments.Count) < 8 && i.Assignments.Count < 2)
                        {
                            assignment.Status = AssignmentStatus.Declined;
                            AddEvent(i, IncidentEventType.Declined, at, i.Status, i.Status, assignment.Responder.UserId, null);
                            Notify(w, op.Id, i, $"{assignment.Responder.User.FullName} declined {i.ReferenceCode}. It needs another responder.", at);
                            w.Busy.Remove(assignment.ResponderId);
                            break;
                        }
                        assignment.Status = AssignmentStatus.Accepted;
                        assignment.AcceptedAtUtc = at;
                        i.DispatchedAtUtc = at;
                        i.Status = IncidentStatus.Dispatched;
                        var name = assignment.Responder.User.FullName;
                        AddEvent(i, IncidentEventType.Accepted, at, IncidentStatus.Triaged, IncidentStatus.Dispatched, assignment.Responder.UserId, $"{name} accepted.");
                        Notify(w, i.ReporterId, i, $"{name} ({assignment.Responder.Unit}) accepted your request {i.ReferenceCode} and will head to you.", at);
                        foreach (var o in w.Operators.Take(2)) Notify(w, o.Id, i, $"{name} accepted {i.ReferenceCode}.", at);
                        break;
                    }
                    return;
                }
                case IncidentStatus.Dispatched:
                {
                    var at = last.AddMinutes(Dur(i, "go", 1, 3.5));
                    if (at > now) return;
                    i.Status = IncidentStatus.EnRoute;
                    assignment!.Status = AssignmentStatus.EnRoute;
                    var name = assignment.Responder.User.FullName;
                    AddEvent(i, IncidentEventType.EnRoute, at, IncidentStatus.Dispatched, IncidentStatus.EnRoute, assignment.Responder.UserId, null);
                    Notify(w, i.ReporterId, i, $"{name} is on the way for {i.ReferenceCode}.", at);
                    break;
                }
                case IncidentStatus.EnRoute:
                {
                    var at = last.AddMinutes(Dur(i, "travel", 6, 28));
                    if (at > now) return;
                    i.Status = IncidentStatus.OnScene;
                    assignment!.Status = AssignmentStatus.OnScene;
                    assignment.ArrivedAtUtc = at;
                    var name = assignment.Responder.User.FullName;
                    AddEvent(i, IncidentEventType.OnScene, at, IncidentStatus.EnRoute, IncidentStatus.OnScene, assignment.Responder.UserId, null);
                    Notify(w, i.ReporterId, i, $"{name} has arrived for {i.ReferenceCode}.", at);
                    break;
                }
                case IncidentStatus.OnScene:
                {
                    var at = last.AddMinutes(Dur(i, "work", 12, 55));
                    if (at > now) return;
                    i.Status = IncidentStatus.Resolved;
                    i.ResolvedAtUtc = at;
                    assignment!.Status = AssignmentStatus.Completed;
                    assignment.CompletedAtUtc = at;
                    var name = assignment.Responder.User.FullName;
                    AddEvent(i, IncidentEventType.Resolved, at, IncidentStatus.OnScene, IncidentStatus.Resolved, assignment.Responder.UserId, null);
                    Notify(w, i.ReporterId, i, $"Your request {i.ReferenceCode} was resolved. Please tell us how it went.", at);
                    foreach (var o in w.Operators.Take(2)) Notify(w, o.Id, i, $"{name} resolved {i.ReferenceCode}.", at);
                    w.Busy.Remove(assignment.ResponderId);
                    break;
                }
                case IncidentStatus.Resolved:
                {
                    var slow = Roll(i, "slowclose") < 15;
                    var at = last.AddMinutes(slow ? Dur(i, "close", 360, 840) : Dur(i, "close", 10, 180));
                    if (at > now) return;
                    i.Status = IncidentStatus.Closed;
                    i.ClosedAtUtc = at;
                    AddEvent(i, IncidentEventType.Closed, at, IncidentStatus.Resolved, IncidentStatus.Closed, op.Id, null);
                    Notify(w, i.ReporterId, i, $"Your request {i.ReferenceCode} is now closed. Thank you for letting us help.", at);
                    break;
                }
                default:
                    return;
            }
        }
    }

    private readonly HashSet<string> notified = [];
    private HashSet<string> fresh = [];
    private HashSet<string> codes = [];

    private void NotifyNew(Incident i, World w)
    {
        if (!fresh.Contains(i.ReferenceCode) || !notified.Add(i.ReferenceCode)) return;
        Notify(w, i.ReporterId, i, $"We received your report {i.ReferenceCode}. An operator will review it shortly.", i.CreatedAtUtc);
        foreach (var o in w.Operators) Notify(w, o.Id, i, $"New {i.Priority} {i.Category} report {i.ReferenceCode} needs triage.", i.CreatedAtUtc);
    }

    private void MaybeFeedback(Incident i, DateTime now)
    {
        if (i.ResolvedAtUtc is null || Roll(i, "fb") >= 60) return;
        var at = i.ResolvedAtUtc.Value.AddMinutes(Dur(i, "fbwait", 5, 120));
        if (at > now) return;
        var r = Roll(i, "stars");
        var rating = r < 58 ? 5 : r < 84 ? 4 : r < 94 ? 3 : 2;
        var pool = rating >= 5 ? SampleData.Praise : rating == 4 ? SampleData.Praise.Concat(SampleData.Mixed).ToArray() : rating == 3 ? SampleData.Mixed : SampleData.Poor;
        string? comment = Roll(i, "fbtext") < 45 ? pool[Math.Abs(HashCode.Combine(i.ReferenceCode, "fbpick")) % pool.Length] : null;
        db.Feedback.Add(new Feedback { Incident = i, ReporterId = i.ReporterId, Rating = rating, Comment = comment, CreatedAtUtc = at });
    }

    private ResponderProfile? PickResponder(Incident i, World w, Random rng, DateTime at)
    {
        var recent = w.Now - at < TimeSpan.FromHours(3);
        var units = PreferredUnits(i.Category);
        var pool = w.Responders.Where(r => (!recent || !w.LiveResponders.Contains(r.Id)) && (!recent || (!w.Busy.Contains(r.Id) && r.Availability != ResponderAvailability.OffDuty))).ToList();
        if (pool.Count == 0) return null;
        double Dist(ResponderProfile r) => Geo.DistanceKm(i.Latitude!.Value, i.Longitude!.Value, r.LastLatitude ?? 23.78, r.LastLongitude ?? 90.40);
        var matched = pool.Where(r => units.Contains(r.Unit)).OrderBy(Dist).Take(3).ToList();
        var chosen = matched.Count > 0 ? matched[Math.Min(matched.Count - 1, rng.Next(100) < 70 ? 0 : 1)] : pool.OrderBy(Dist).First();
        return chosen;
    }

    private static ResponderUnit[] PreferredUnits(IncidentCategory c) => c switch
    {
        IncidentCategory.Medical => [ResponderUnit.Ambulance],
        IncidentCategory.Fire => [ResponderUnit.Fire],
        IncidentCategory.Police or IncidentCategory.WomenChildSafety or IncidentCategory.MissingPerson => [ResponderUnit.Police],
        IncidentCategory.Accident => [ResponderUnit.Ambulance, ResponderUnit.Rescue],
        IncidentCategory.Disaster or IncidentCategory.WaterRescue => [ResponderUnit.Rescue, ResponderUnit.Fire],
        _ => []
    };

    private async Task RefreshRespondersAsync(World w, Random rng, CancellationToken ct)
    {
        var active = Assignment.ActiveStatuses;
        var jobs = await db.Assignments.Where(a => active.Contains(a.Status)).Select(a => new { a.ResponderId, a.Status, a.Incident.Latitude, a.Incident.Longitude, a.OfferedAtUtc }).ToListAsync(ct);
        var byResponder = jobs.ToLookup(j => j.ResponderId);
        foreach (var r in w.Responders)
        {
            var job = byResponder[r.Id].FirstOrDefault();
            var isLive = w.LiveResponders.Contains(r.Id);
            if (job is not null)
            {
                r.Availability = job.Status == AssignmentStatus.Offered ? ResponderAvailability.Available : ResponderAvailability.Busy;
                if (job.Latitude is not null && r.LastLatitude is not null && job.Status is AssignmentStatus.EnRoute or AssignmentStatus.OnScene or AssignmentStatus.Accepted)
                {
                    var f = job.Status == AssignmentStatus.OnScene ? 1.0 : 0.45;
                    r.LastLatitude += (job.Latitude.Value - r.LastLatitude.Value) * f;
                    r.LastLongitude += (job.Longitude!.Value - r.LastLongitude!.Value) * f;
                }
            }
            else if (!isLive)
            {
                var slot = HashCode.Combine(r.Id, w.Now.AddHours(6).Date, w.Now.AddHours(6).Hour / 6);
                r.Availability = new Random(slot).Next(100) < 12 ? ResponderAvailability.OffDuty : ResponderAvailability.Available;
            }
            else if (r.Availability == ResponderAvailability.Busy) r.Availability = ResponderAvailability.Available;
            r.LastLocationAtUtc = w.Now.AddSeconds(-rng.Next(20, 480));
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task PruneAsync(DateTime now, CancellationToken ct)
    {
        var cutoff = now.AddDays(-KeepDays);
        var old = db.Incidents.Where(i => i.CreatedAtUtc < cutoff);
        await db.Notifications.Where(n => n.CreatedAtUtc < now.AddDays(-14) || (n.IncidentId != null && n.Incident!.CreatedAtUtc < cutoff)).ExecuteDeleteAsync(ct);
        await db.Feedback.Where(f => f.Incident.CreatedAtUtc < cutoff).ExecuteDeleteAsync(ct);
        await db.Assignments.Where(a => a.Incident.CreatedAtUtc < cutoff).ExecuteDeleteAsync(ct);
        await db.IncidentEvents.Where(e => e.Incident.CreatedAtUtc < cutoff).ExecuteDeleteAsync(ct);
        await old.ExecuteDeleteAsync(ct);
        await db.AuditLogs.Where(a => a.AtUtc < now.AddDays(-120)).ExecuteDeleteAsync(ct);
    }
}

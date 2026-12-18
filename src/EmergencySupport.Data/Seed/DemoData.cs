using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Data.Seed;

public static class DemoData
{
    public const string DemoDomain = "@demo.example";
    public const string AdminEmail = "admin" + DemoDomain;
    public const string OperatorEmail = "operator" + DemoDomain;
    public const string ResponderEmail = "responder" + DemoDomain;
    public const string CitizenEmail = "citizen" + DemoDomain;

    private sealed record Person(string Email, string Name, string Role, string Phone, string Address, ResponderUnit? Unit = null,
        double? Lat = null, double? Lon = null);

    private static string Mail(string local) => local + DemoDomain;

    private static readonly Person[] People =
    [
        new(AdminEmail, "Farhana Islam", Roles.Admin, "01000-000001", "Control room, Shahbagh"),
        new(OperatorEmail, "Tanvir Ahmed", Roles.Operator, "01000-000002", "Control room, Shahbagh"),
        new(Mail("operator2"), "Mehnaz Chowdhury", Roles.Operator, "01000-000003", "Control room, Shahbagh"),
        new(Mail("operator3"), "Nabil Rahman", Roles.Operator, "01000-000004", "Control room, Shahbagh"),

        new(ResponderEmail, "Rafiq Hasan", Roles.Responder, "01000-000101", "Dhanmondi station", ResponderUnit.Ambulance, 23.7470, 90.3760),
        new(Mail("responder2"), "Sadia Akter", Roles.Responder, "01000-000102", "Gulshan station", ResponderUnit.Ambulance, 23.7925, 90.4140),
        new(Mail("responder3"), "Imran Hossain", Roles.Responder, "01000-000103", "Motijheel station", ResponderUnit.Fire, 23.7335, 90.4165),
        new(Mail("responder4"), "Shamim Reza", Roles.Responder, "01000-000104", "Uttara station", ResponderUnit.Police, 23.8759, 90.3795),
        new(Mail("responder5"), "Joy Das", Roles.Responder, "01000-000105", "Mohammadpur station", ResponderUnit.Rescue, 23.7662, 90.3590),
        new(Mail("responder6"), "Lamia Sultana", Roles.Responder, "01000-000106", "Mirpur station", ResponderUnit.Fire, 23.8069, 90.3687),
        new(Mail("responder7"), "Kamal Uddin", Roles.Responder, "01000-000107", "Mirpur station", ResponderUnit.Ambulance, 23.8050, 90.3640),
        new(Mail("responder8"), "Zahid Hasan", Roles.Responder, "01000-000108", "Tejgaon station", ResponderUnit.Fire, 23.7640, 90.3920),
        new(Mail("responder9"), "Tasnim Ferdous", Roles.Responder, "01000-000109", "Banani station", ResponderUnit.Police, 23.7937, 90.4066),
        new(Mail("responder10"), "Parvez Alam", Roles.Responder, "01000-000110", "Sadarghat station", ResponderUnit.Rescue, 23.7104, 90.4074),

        new(CitizenEmail, "Nusrat Jahan", Roles.Citizen, "01000-000201", "House 12, Road 5, Dhanmondi, Dhaka"),
        new(Mail("citizen2"), "Arif Mahmud", Roles.Citizen, "01000-000202", "Flat 4B, Mirpur 10, Dhaka"),
        new(Mail("citizen3"), "Mahin Chowdhury", Roles.Citizen, "01000-000203", "Sector 7, Uttara, Dhaka"),
        new(Mail("citizen4"), "Sumaiya Khan", Roles.Citizen, "01000-000204", "Road 27, Dhanmondi, Dhaka"),
        new(Mail("citizen5"), "Tareq Aziz", Roles.Citizen, "01000-000205", "Mirpur 2, Dhaka"),
        new(Mail("citizen6"), "Priya Sen", Roles.Citizen, "01000-000206", "Kamalapur, Dhaka"),
        new(Mail("citizen7"), "Rashed Kabir", Roles.Citizen, "01000-000207", "Jatrabari, Dhaka"),
        new(Mail("citizen8"), "Anika Tabassum", Roles.Citizen, "01000-000208", "Banani, Dhaka"),
    ];

    private static readonly string[] OffDutyResponders = [Mail("responder8")];

    public static async Task EnsureUsersAsync(AppDbContext db, UserManager<AppUser> users, string password)
    {
        foreach (var p in People)
        {
            var user = await users.FindByEmailAsync(p.Email);
            if (user is null)
            {
                user = await DbInitializer.CreateUserAsync(users, p.Email, p.Name, p.Role, password, p.Phone, p.Address);
            }
            else if (!await users.CheckPasswordAsync(user, password))
            {
                var token = await users.GeneratePasswordResetTokenAsync(user);
                await users.ResetPasswordAsync(user, token, password);
            }

            if (!user.IsActive)
            {
                user.IsActive = true;
                await users.UpdateAsync(user);
            }
            await users.SetLockoutEnabledAsync(user, false);

            if (p.Unit is { } unit && !await db.ResponderProfiles.AnyAsync(r => r.UserId == user.Id))
            {
                db.ResponderProfiles.Add(new ResponderProfile
                {
                    UserId = user.Id,
                    Unit = unit,
                    Availability = ResponderAvailability.Available,
                    LastLatitude = p.Lat,
                    LastLongitude = p.Lon,
                    LastLocationAtUtc = DateTime.UtcNow.AddMinutes(-5)
                });
            }
        }
        await db.SaveChangesAsync();
    }

    public static async Task ResetAsync(AppDbContext db, UserManager<AppUser> users)
    {
        await db.Notifications.ExecuteDeleteAsync();
        await db.Feedback.ExecuteDeleteAsync();
        await db.Assignments.ExecuteDeleteAsync();
        await db.IncidentEvents.ExecuteDeleteAsync();
        await db.Incidents.ExecuteDeleteAsync();
        await RemoveStaleVisitorsAsync(db, users);
        await SeedIncidentsAsync(db, users);
    }

    private static async Task RemoveStaleVisitorsAsync(AppDbContext db, UserManager<AppUser> users)
    {
        var cutoff = DateTime.UtcNow.AddHours(-24);
        var citizenRoleId = await db.Roles.Where(r => r.Name == Roles.Citizen).Select(r => r.Id).FirstOrDefaultAsync();
        var stale = await db.Users
            .Where(u => u.CreatedAtUtc < cutoff && !u.Email!.EndsWith(DemoDomain)
                        && db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == citizenRoleId))
            .ToListAsync();
        foreach (var user in stale) await users.DeleteAsync(user);
    }

    private sealed record Place(string Name, double Lat, double Lon);

    private static readonly Place[] Places =
    [
        new("Dhanmondi 27", 23.7561, 90.3772), new("Dhanmondi, Road 8A", 23.7519, 90.3760),
        new("Gulshan 1 circle", 23.7806, 90.4166), new("Gulshan 2 circle", 23.7925, 90.4140),
        new("Banani, Road 11", 23.7937, 90.4066), new("Mirpur 10 circle", 23.8070, 90.3688),
        new("Mirpur 2", 23.8059, 90.3654), new("Uttara, Sector 7", 23.8752, 90.3990),
        new("Uttara, Sector 4", 23.8745, 90.3933), new("Motijheel", 23.7330, 90.4172),
        new("Mohammadpur bus stand", 23.7662, 90.3586), new("Tejgaon industrial area", 23.7640, 90.3920),
        new("Sadarghat, Old Dhaka", 23.7104, 90.4074), new("Farmgate", 23.7561, 90.3896),
        new("Shahbagh", 23.7389, 90.3957), new("Malibagh", 23.7497, 90.4130),
        new("Badda", 23.7806, 90.4258), new("Rampura bridge", 23.7611, 90.4247),
        new("Khilgaon", 23.7507, 90.4289), new("Jatrabari", 23.7104, 90.4349),
        new("Kamalapur", 23.7314, 90.4258), new("Bashundhara R/A", 23.8193, 90.4526),
    ];

    private static readonly Dictionary<IncidentCategory, string[]> Descriptions = new()
    {
        [IncidentCategory.Medical] =
        [
            "Elderly man collapsed and is not responding. Family is giving chest compressions.",
            "Woman in labour, contractions two minutes apart. Cannot reach the hospital by car.",
            "Chest pain and shortness of breath, patient is awake and sweating heavily.",
            "Child with a high fever had a seizure and is now drowsy.",
            "Diabetic patient found confused and shaking, family cannot wake him fully.",
            "Person fainted at the bus stop in the heat and is not fully alert.",
            "Severe allergic reaction after a meal, lips and face swelling.",
            "Fall from a staircase, suspected broken hip, elderly resident in pain."
        ],
        [IncidentCategory.Fire] =
        [
            "Kitchen fire spreading to the next shop in a commercial building. Two people still inside.",
            "Heavy smoke coming from a roadside market stall near the bus stop. Flames visible.",
            "Small electrical fire in a meter room, power already cut.",
            "Gas cylinder leaking in a restaurant kitchen, strong smell, staff evacuated.",
            "Fire on the third floor of a residential building, stairwell filling with smoke.",
            "Vehicle on fire under the flyover, traffic stopped."
        ],
        [IncidentCategory.Police] =
        [
            "Suspected break-in at the neighbouring flat. Residents are sheltering on the upper floor.",
            "Bag snatching, the suspect fled on foot. Victim is shaken but unhurt.",
            "Violent argument outside a shop, a man is threatening others with an iron rod.",
            "Group harassing women outside a coaching centre, a crowd is gathering.",
            "Unattended bag left at the bus terminal entrance, people moving away.",
            "Missing child, six years old in a blue shirt, last seen near the market entrance."
        ],
        [IncidentCategory.Accident] =
        [
            "Two cars collided at the junction. One driver has a leg injury and cannot get out.",
            "Rickshaw overturned after a truck clipped it. Rider is conscious with a shoulder injury.",
            "Motorbike hit a pedestrian, minor bleeding, the rider is sitting by the road.",
            "Bus hit the divider, several passengers hurt and the road is blocked.",
            "CNG auto-rickshaw flipped near the bridge ramp, driver is trapped.",
            "Pedestrian hit by a speeding bike and is not moving.",
            "Cyclist knocked down by a delivery van, head injury."
        ],
        [IncidentCategory.Disaster] =
        [
            "Waterlogged road after heavy rain, a car is stranded with an elderly passenger inside.",
            "Boundary wall collapsed after rain, a rickshaw is buried under bricks.",
            "Tree fell across the road onto a parked car, a power line is down.",
            "Water entering ground-floor homes in the lane, families need help moving.",
            "Scaffolding collapsed at a building site, workers may be trapped."
        ],
        [IncidentCategory.Other] =
        [
            "Open manhole without a cover on a busy footpath, risk of falls.",
            "Loud explosion-like noise near the factory, residents unsure of the cause.",
            "Elderly person lost and disoriented near the railway station."
        ]
    };

    private static readonly string[] RejectReasons =
    [
        "Duplicate of an existing report.",
        "Confirmed as a false alarm after a call back.",
        "Not an emergency. The caller was advised to contact the local ward office."
    ];

    private sealed record Spec(
        IncidentCategory Category, IncidentPriority Priority, IncidentStatus Status, int MinutesAgo,
        string Description, Place Place, string Reporter, string? Responder = null,
        bool InDanger = false, bool OfferOnly = false, int AckAfter = 3, int AcceptAfter = 6, int ArriveAfter = 14,
        int ResolveAfter = 32, int? Rating = null, string? Comment = null, string? RejectReason = null);

    private static Place PlaceByName(string name) => Places.First(p => p.Name == name);

    public static async Task SeedIncidentsAsync(AppDbContext db, UserManager<AppUser> users)
    {
        var now = DateTime.UtcNow;
        var byEmail = new Dictionary<string, AppUser>();
        foreach (var p in People) byEmail[p.Email] = (await users.FindByEmailAsync(p.Email))!;
        var profiles = await db.ResponderProfiles.ToDictionaryAsync(r => r.UserId);
        var op = byEmail[OperatorEmail];
        var rng = new Random(2026);
        var codes = new HashSet<string>();

        var specs = new List<Spec>
        {
            new(IncidentCategory.Medical, IncidentPriority.Critical, IncidentStatus.Submitted, 2, Descriptions[IncidentCategory.Medical][0],
                PlaceByName("Dhanmondi, Road 8A"), CitizenEmail, InDanger: true),
            new(IncidentCategory.Fire, IncidentPriority.High, IncidentStatus.Submitted, 5, Descriptions[IncidentCategory.Fire][1],
                PlaceByName("Mirpur 10 circle"), Mail("citizen2"), InDanger: true),
            new(IncidentCategory.Disaster, IncidentPriority.Medium, IncidentStatus.Submitted, 9, Descriptions[IncidentCategory.Disaster][0],
                PlaceByName("Jatrabari"), Mail("citizen7")),
            new(IncidentCategory.Medical, IncidentPriority.High, IncidentStatus.Triaged, 11, Descriptions[IncidentCategory.Medical][2],
                PlaceByName("Dhanmondi 27"), Mail("citizen4"), ResponderEmail, OfferOnly: true, AckAfter: 3),
            new(IncidentCategory.Accident, IncidentPriority.Medium, IncidentStatus.Triaged, 17, Descriptions[IncidentCategory.Accident][0],
                PlaceByName("Banani, Road 11"), CitizenEmail, AckAfter: 4),
            new(IncidentCategory.Police, IncidentPriority.High, IncidentStatus.Triaged, 23, Descriptions[IncidentCategory.Police][0],
                PlaceByName("Uttara, Sector 7"), Mail("citizen3"), AckAfter: 5, InDanger: true),
            new(IncidentCategory.Other, IncidentPriority.Low, IncidentStatus.Triaged, 38, Descriptions[IncidentCategory.Other][0],
                PlaceByName("Kamalapur"), Mail("citizen6"), AckAfter: 6),
            new(IncidentCategory.Accident, IncidentPriority.Medium, IncidentStatus.Dispatched, 19, Descriptions[IncidentCategory.Accident][1],
                PlaceByName("Mohammadpur bus stand"), CitizenEmail, Mail("responder5"), AckAfter: 4, AcceptAfter: 9),
            new(IncidentCategory.Accident, IncidentPriority.High, IncidentStatus.EnRoute, 26, Descriptions[IncidentCategory.Accident][3],
                PlaceByName("Mirpur 2"), Mail("citizen5"), Mail("responder7"), InDanger: true, AckAfter: 2, AcceptAfter: 5),
            new(IncidentCategory.Fire, IncidentPriority.Critical, IncidentStatus.EnRoute, 31, Descriptions[IncidentCategory.Fire][0],
                PlaceByName("Motijheel"), CitizenEmail, Mail("responder3"), InDanger: true, AckAfter: 2, AcceptAfter: 5),
            new(IncidentCategory.Medical, IncidentPriority.High, IncidentStatus.OnScene, 47, Descriptions[IncidentCategory.Medical][1],
                PlaceByName("Gulshan 2 circle"), Mail("citizen2"), Mail("responder2"), AckAfter: 3, AcceptAfter: 6, ArriveAfter: 15),
            new(IncidentCategory.Fire, IncidentPriority.Medium, IncidentStatus.Resolved, 95, Descriptions[IncidentCategory.Fire][2],
                PlaceByName("Tejgaon industrial area"), CitizenEmail, Mail("responder6"), AckAfter: 4, AcceptAfter: 5, ArriveAfter: 12, ResolveAfter: 38),
        };

        var citizens = People.Where(p => p.Role == Roles.Citizen).Select(p => p.Email).ToArray();
        var citizenWeights = new[] { 4, 2, 2, 1, 1, 1, 1, 1 };
        string PickCitizen()
        {
            var roll = rng.Next(citizenWeights.Sum());
            for (var i = 0; i < citizens.Length; i++) { roll -= citizenWeights[i]; if (roll < 0) return citizens[i]; }
            return citizens[0];
        }

        var respondersByUnit = People.Where(p => p.Unit is not null).GroupBy(p => p.Unit!.Value).ToDictionary(g => g.Key, g => g.Select(p => p.Email).ToArray());
        ResponderUnit UnitFor(IncidentCategory c) => c switch
        {
            IncidentCategory.Fire => ResponderUnit.Fire,
            IncidentCategory.Police => ResponderUnit.Police,
            IncidentCategory.Disaster => ResponderUnit.Rescue,
            _ => ResponderUnit.Ambulance
        };

        var hourWeights = new[] { 1, 1, 1, 1, 1, 2, 3, 5, 7, 8, 6, 5, 5, 5, 5, 6, 7, 8, 9, 9, 8, 6, 4, 2 };
        int PickHour()
        {
            var roll = rng.Next(hourWeights.Sum());
            for (var h = 0; h < 24; h++) { roll -= hourWeights[h]; if (roll < 0) return h; }
            return 12;
        }

        var midnight = now.Date;
        for (var i = 0; i < 72; i++)
        {
            var daysAgo = (int)Math.Floor(Math.Pow(rng.NextDouble(), 1.35) * 45);
            var created = midnight.AddDays(-daysAgo).AddHours(PickHour()).AddMinutes(rng.Next(60));
            if (created > now.AddMinutes(-150)) created = created.AddDays(-1);
            var minutesAgo = (int)(now - created).TotalMinutes;

            var category = (IncidentCategory)new[] { 0, 0, 0, 1, 1, 2, 3, 3, 3, 4, 5 }[rng.Next(11)];
            var inDanger = rng.Next(100) < 40;
            var priority = PriorityAdvisor.Suggest(category, inDanger);
            if (rng.Next(100) < 25) priority = (IncidentPriority)Math.Clamp((int)priority + (rng.Next(2) == 0 ? -1 : 1), 0, 3);

            var roll = rng.Next(100);
            var recent = minutesAgo < 2 * 24 * 60;
            var status = recent
                ? roll < 45 ? IncidentStatus.Resolved : roll < 82 ? IncidentStatus.Closed : roll < 92 ? IncidentStatus.Rejected : IncidentStatus.Cancelled
                : roll < 86 ? IncidentStatus.Closed : roll < 94 ? IncidentStatus.Rejected : IncidentStatus.Cancelled;

            int? rating = null;
            string? comment = null;
            if (status is IncidentStatus.Closed or IncidentStatus.Resolved && rng.Next(100) < 75)
            {
                var r = rng.Next(100);
                rating = r < 60 ? 5 : r < 84 ? 4 : r < 94 ? 3 : 2;
                comment = rating switch
                {
                    5 => new[] { "Quick and calm. Thank you.", "They arrived faster than I expected.", "Very professional, kept us informed." }[rng.Next(3)],
                    4 => "Good response, though the call back took a few minutes.",
                    3 => "Helpful, but the wait felt long.",
                    _ => "Help came late and I had to call twice."
                };
                if (rng.Next(100) < 35) comment = null;
            }

            var unitPool = respondersByUnit[UnitFor(category)];
            var texts = Descriptions[category];
            specs.Add(new Spec(category, priority, status, minutesAgo, texts[rng.Next(texts.Length)], Places[rng.Next(Places.Length)],
                PickCitizen(), unitPool[rng.Next(unitPool.Length)], inDanger, AckAfter: rng.Next(1, 9), AcceptAfter: rng.Next(2, 11),
                ArriveAfter: rng.Next(7, 23), ResolveAfter: rng.Next(18, 62), Rating: rating, Comment: comment,
                RejectReason: RejectReasons[rng.Next(RejectReasons.Length)]));
        }

        var incidents = new List<(Spec Spec, Incident Incident)>();
        foreach (var s in specs.OrderByDescending(x => x.MinutesAgo))
        {
            var incident = Build(s, now, byEmail, profiles, op, codes, rng);
            incidents.Add((s, incident));
            db.Incidents.Add(incident);
        }

        foreach (var profile in profiles.Values)
        {
            var email = People.First(p => byEmail[p.Email].Id == profile.UserId).Email;
            var busy = incidents.Any(x => x.Spec.Responder == email && x.Spec.Status is IncidentStatus.Dispatched or IncidentStatus.EnRoute or IncidentStatus.OnScene);
            profile.Availability = busy ? ResponderAvailability.Busy
                : OffDutyResponders.Contains(email) ? ResponderAvailability.OffDuty : ResponderAvailability.Available;
            var person = People.First(p => p.Email == email);
            profile.LastLatitude = person.Lat;
            profile.LastLongitude = person.Lon;
            profile.LastLocationAtUtc = now.AddMinutes(-rng.Next(1, 14));
        }

        await db.SaveChangesAsync();

        var live = incidents.Where(x => x.Spec.MinutesAgo < 180
            && x.Spec.Status is not (IncidentStatus.Closed or IncidentStatus.Rejected or IncidentStatus.Cancelled));
        foreach (var (spec, i) in live)
        {
            var ago = (int)Math.Max(1, (now - i.CreatedAtUtc).TotalMinutes - 1);
            var reporter = byEmail[spec.Reporter];
            var first = spec.Responder is null ? "A responder" : byEmail[spec.Responder].FullName.Split(' ')[0];
            var message = spec.Status switch
            {
                IncidentStatus.Submitted => $"We received your report {i.ReferenceCode}. An operator will review it shortly.",
                IncidentStatus.Triaged => $"An operator reviewed your report {i.ReferenceCode} and is arranging a responder.",
                IncidentStatus.Dispatched => $"{first} accepted your request {i.ReferenceCode}.",
                IncidentStatus.EnRoute => $"{first} is on the way for {i.ReferenceCode}.",
                IncidentStatus.OnScene => $"{first} has arrived for {i.ReferenceCode}.",
                _ => $"Your request {i.ReferenceCode} was resolved. Please rate the response."
            };
            db.Notifications.Add(new Notification { UserId = reporter.Id, IncidentId = i.Id, Message = message, CreatedAtUtc = now.AddMinutes(-Math.Min(ago, 20)), IsRead = spec.Status == IncidentStatus.OnScene });

            if (spec.Status == IncidentStatus.Submitted)
            {
                foreach (var email in new[] { OperatorEmail, Mail("operator2") })
                    db.Notifications.Add(new Notification { UserId = byEmail[email].Id, IncidentId = i.Id, Message = $"New {i.Priority} {i.Category} report {i.ReferenceCode} needs review.", CreatedAtUtc = now.AddMinutes(-Math.Min(ago, 9)) });
            }
            if (spec.OfferOnly && spec.Responder is not null)
                db.Notifications.Add(new Notification { UserId = byEmail[spec.Responder].Id, IncidentId = i.Id, Message = $"New offer: {i.Priority} {i.Category}, {spec.Place.Name}.", CreatedAtUtc = now.AddMinutes(-3) });
        }
        db.AuditLogs.Add(new AuditLog { Action = "DemoDataReset", Details = "Demo data (re)generated.", AtUtc = now });
        await db.SaveChangesAsync();
    }

    private static Incident Build(Spec s, DateTime now, Dictionary<string, AppUser> users,
        Dictionary<int, ResponderProfile> profiles, AppUser op, HashSet<string> codes, Random rng)
    {
        var created = now.AddMinutes(-s.MinutesAgo);
        var reporter = users[s.Reporter];
        var codeRng = new Random(HashCode.Combine(s.MinutesAgo, s.Description.Length, s.Place.Name.Length, rng.Next()));
        string code;
        do { code = ReferenceCodes.New(created, codeRng); } while (!codes.Add(code));
        var jitter = () => (rng.NextDouble() - 0.5) * 0.0024;
        var inc = new Incident
        {
            ReferenceCode = code,
            Reporter = reporter,
            Category = s.Category,
            Priority = s.Priority,
            Status = s.Status,
            Description = s.Description,
            InDanger = s.InDanger,
            Latitude = Math.Round(s.Place.Lat + jitter(), 6),
            Longitude = Math.Round(s.Place.Lon + jitter(), 6),
            AddressText = s.Place.Name,
            ContactPhone = reporter.PhoneNumber ?? "01000-000200",
            CreatedAtUtc = created
        };

        void Ev(IncidentEventType type, DateTime at, IncidentStatus? from, IncidentStatus? to, int? actor, string? note = null) =>
            inc.Events.Add(new IncidentEvent { Type = type, AtUtc = at, FromStatus = from, ToStatus = to, ActorId = actor, Note = note });

        Ev(IncidentEventType.Submitted, created, null, IncidentStatus.Submitted, reporter.Id, "Report submitted.");

        if (s.Status == IncidentStatus.Rejected)
        {
            inc.AcknowledgedAtUtc = created.AddMinutes(s.AckAfter);
            Ev(IncidentEventType.Rejected, inc.AcknowledgedAtUtc.Value, IncidentStatus.Submitted, IncidentStatus.Rejected, op.Id, s.RejectReason ?? RejectReasons[0]);
            return inc;
        }
        if (s.Status == IncidentStatus.Cancelled)
        {
            Ev(IncidentEventType.Cancelled, created.AddMinutes(s.AckAfter), IncidentStatus.Submitted, IncidentStatus.Cancelled, reporter.Id, "Cancelled by the reporter.");
            return inc;
        }
        if (s.Status == IncidentStatus.Submitted) return inc;

        inc.AcknowledgedAtUtc = created.AddMinutes(s.AckAfter);
        Ev(IncidentEventType.Triaged, inc.AcknowledgedAtUtc.Value, IncidentStatus.Submitted, IncidentStatus.Triaged, op.Id, $"Confirmed as {s.Priority}.");

        if (s.Responder is null) return inc;
        var responder = users[s.Responder];
        var profile = profiles[responder.Id];
        var offered = inc.AcknowledgedAtUtc.Value.AddMinutes(1);
        var assignment = new Assignment { Responder = profile, AssignedBy = op, OfferedAtUtc = offered };
        inc.Assignments.Add(assignment);
        Ev(IncidentEventType.Offered, offered, null, null, op.Id, $"Offered to {responder.FullName}.");
        if (s.OfferOnly) return inc;

        var accepted = created.AddMinutes(s.AckAfter + s.AcceptAfter);
        assignment.Status = AssignmentStatus.Accepted;
        assignment.AcceptedAtUtc = accepted;
        inc.DispatchedAtUtc = accepted;
        inc.Status = IncidentStatus.Dispatched;
        Ev(IncidentEventType.Accepted, accepted, IncidentStatus.Triaged, IncidentStatus.Dispatched, responder.Id, $"{responder.FullName} accepted.");
        if (s.Status == IncidentStatus.Dispatched) return inc;

        var enRoute = accepted.AddMinutes(1);
        assignment.Status = AssignmentStatus.EnRoute;
        inc.Status = IncidentStatus.EnRoute;
        Ev(IncidentEventType.EnRoute, enRoute, IncidentStatus.Dispatched, IncidentStatus.EnRoute, responder.Id);
        if (s.Status == IncidentStatus.EnRoute) return inc;

        var arrived = accepted.AddMinutes(s.ArriveAfter);
        assignment.Status = AssignmentStatus.OnScene;
        assignment.ArrivedAtUtc = arrived;
        inc.Status = IncidentStatus.OnScene;
        Ev(IncidentEventType.OnScene, arrived, IncidentStatus.EnRoute, IncidentStatus.OnScene, responder.Id);
        if (s.Status == IncidentStatus.OnScene) return inc;

        var resolved = created.AddMinutes(s.AckAfter + s.AcceptAfter + s.ResolveAfter);
        assignment.Status = AssignmentStatus.Completed;
        assignment.CompletedAtUtc = resolved;
        inc.ResolvedAtUtc = resolved;
        inc.Status = IncidentStatus.Resolved;
        Ev(IncidentEventType.Resolved, resolved, IncidentStatus.OnScene, IncidentStatus.Resolved, responder.Id, "Handled and handed over.");
        if (s.Rating is { } rating)
            inc.Feedback = new Feedback { Reporter = reporter, Rating = rating, Comment = s.Comment, CreatedAtUtc = resolved.AddMinutes(30) };
        if (s.Status == IncidentStatus.Resolved) return inc;

        inc.ClosedAtUtc = resolved.AddHours(1);
        inc.Status = IncidentStatus.Closed;
        Ev(IncidentEventType.Closed, inc.ClosedAtUtc.Value, IncidentStatus.Resolved, IncidentStatus.Closed, op.Id);
        return inc;
    }
}

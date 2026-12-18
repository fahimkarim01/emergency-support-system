using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Data.Seed;

public static class DemoData
{
    public const string AdminEmail = "admin@demo.example";
    public const string OperatorEmail = "operator@demo.example";
    public const string ResponderEmail = "responder@demo.example";
    public const string CitizenEmail = "citizen@demo.example";

    private sealed record Person(string Email, string Name, string Role, string Phone, string Address, ResponderUnit? Unit = null,
        double? Lat = null, double? Lon = null, ResponderAvailability Availability = ResponderAvailability.Available);

    private static readonly Person[] People =
    [
        new(AdminEmail, "Farhana Islam", Roles.Admin, "01000-000001", "Platform administration"),
        new(OperatorEmail, "Tanvir Ahmed", Roles.Operator, "01000-000002", "Dispatch centre"),
        new("operator2@demo.example", "Mehnaz Chowdhury", Roles.Operator, "01000-000003", "Dispatch centre"),
        new(ResponderEmail, "Rafiq Hasan", Roles.Responder, "01000-000101", "Dhanmondi station", ResponderUnit.Ambulance, 23.7461, 90.3742),
        new("responder2@demo.example", "Sadia Akter", Roles.Responder, "01000-000102", "Gulshan station", ResponderUnit.Ambulance, 23.7925, 90.4078),
        new("responder3@demo.example", "Imran Hossain", Roles.Responder, "01000-000103", "Motijheel station", ResponderUnit.Fire, 23.7330, 90.4172),
        new("responder4@demo.example", "Shamim Reza", Roles.Responder, "01000-000104", "Uttara station", ResponderUnit.Police, 23.8759, 90.3795),
        new("responder5@demo.example", "Joy Das", Roles.Responder, "01000-000105", "Mohammadpur station", ResponderUnit.Rescue, 23.7662, 90.3586),
        new("responder6@demo.example", "Lamia Sultana", Roles.Responder, "01000-000106", "Mirpur station", ResponderUnit.Fire, 23.8069, 90.3687),
        new(CitizenEmail, "Nusrat Jahan", Roles.Citizen, "01000-000201", "House 12, Road 5, Dhanmondi, Dhaka"),
        new("citizen2@demo.example", "Arif Mahmud", Roles.Citizen, "01000-000202", "Flat 4B, Mirpur 10, Dhaka"),
    ];

    public static async Task EnsureUsersAsync(AppDbContext db, UserManager<AppUser> users, string password)
    {
        foreach (var p in People)
        {
            if (await users.FindByEmailAsync(p.Email) is not null) continue;
            var user = await DbInitializer.CreateUserAsync(users, p.Email, p.Name, p.Role, password, p.Phone, p.Address);
            if (p.Unit is { } unit)
            {
                db.ResponderProfiles.Add(new ResponderProfile
                {
                    UserId = user.Id,
                    Unit = unit,
                    Availability = p.Availability,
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
        await SeedIncidentsAsync(db, users);
    }

    private sealed record Spec(
        IncidentCategory Category, IncidentPriority Priority, IncidentStatus Status, int MinutesAgo,
        string Description, string Address, double Lat, double Lon, string Reporter, string? Responder = null,
        bool InDanger = false, int AckAfter = 3, int AcceptAfter = 6, int ArriveAfter = 14, int ResolveAfter = 32, int? Rating = null, string? Comment = null);

    public static async Task SeedIncidentsAsync(AppDbContext db, UserManager<AppUser> users)
    {
        var now = DateTime.UtcNow;
        var byEmail = new Dictionary<string, AppUser>();
        foreach (var p in People) byEmail[p.Email] = (await users.FindByEmailAsync(p.Email))!;
        var profiles = await db.ResponderProfiles.ToDictionaryAsync(r => r.UserId);
        var op = byEmail[OperatorEmail];
        var rng = new Random(2026);
        var codes = new HashSet<string>();

        var live = new List<Spec>
        {
            new(IncidentCategory.Medical, IncidentPriority.Critical, IncidentStatus.Submitted, 2,
                "Elderly man collapsed in the corridor and is not responding. Neighbours are with him.",
                "House 12, Road 5, Dhanmondi", 23.7468, 90.3751, CitizenEmail, InDanger: true),
            new(IncidentCategory.Fire, IncidentPriority.High, IncidentStatus.Submitted, 6,
                "Heavy smoke coming from a roadside market stall near the bus stop. Flames visible.",
                "Mirpur 10 Circle, Dhaka", 23.8070, 90.3688, "citizen2@demo.example", InDanger: true),
            new(IncidentCategory.Accident, IncidentPriority.Medium, IncidentStatus.Triaged, 16,
                "Two cars collided at the junction. One driver has a leg injury and cannot get out.",
                "Banani Road 11 junction", 23.7937, 90.4066, CitizenEmail, AckAfter: 4),
            new(IncidentCategory.Police, IncidentPriority.High, IncidentStatus.Triaged, 24,
                "Suspected break-in at the neighbouring flat. Residents are sheltering on the upper floor.",
                "Sector 7, Uttara", 23.8752, 90.3990, "citizen2@demo.example", AckAfter: 5, InDanger: true),
            new(IncidentCategory.Fire, IncidentPriority.Critical, IncidentStatus.EnRoute, 31,
                "Kitchen fire spreading to the next shop in a commercial building. Two people still inside.",
                "Dilkusha C/A, Motijheel", 23.7331, 90.4170, CitizenEmail, "responder3@demo.example", InDanger: true, AckAfter: 2, AcceptAfter: 5),
            new(IncidentCategory.Medical, IncidentPriority.High, IncidentStatus.OnScene, 47,
                "Woman in labour, contractions two minutes apart. Cannot reach the hospital by car.",
                "Gulshan 2, near the circle", 23.7925, 90.4140, "citizen2@demo.example", "responder2@demo.example", InDanger: false, AckAfter: 3, AcceptAfter: 6, ArriveAfter: 15),
            new(IncidentCategory.Accident, IncidentPriority.Medium, IncidentStatus.Dispatched, 19,
                "Rickshaw overturned after a truck clipped it. Rider is conscious with a shoulder injury.",
                "Mohammadpur bus stand", 23.7662, 90.3586, CitizenEmail, "responder5@demo.example", AckAfter: 4, AcceptAfter: 9),
        };

        var categories = Enum.GetValues<IncidentCategory>();
        var places = new (string Name, double Lat, double Lon)[]
        {
            ("Dhanmondi 27", 23.7561, 90.3772), ("Gulshan 1", 23.7806, 90.4166), ("Banani 11", 23.7937, 90.4066),
            ("Mirpur 2", 23.8059, 90.3654), ("Uttara Sector 4", 23.8745, 90.3933), ("Motijheel", 23.7330, 90.4172),
            ("Mohammadpur", 23.7662, 90.3586), ("Old Dhaka, Sadarghat", 23.7104, 90.4074), ("Tejgaon", 23.7640, 90.3920)
        };
        string[] sampleText =
        [
            "Chest pain and shortness of breath, patient is awake.",
            "Small electrical fire in a meter room, power already cut.",
            "Motorbike collision with a pedestrian, minor bleeding.",
            "Child fell from a balcony railing onto a lower roof, conscious.",
            "Gas smell reported on the ground floor of a residential building.",
            "Flooded lower road, a stranded car with an elderly passenger.",
            "Bag snatching and the suspect fled on foot; victim is shaken.",
            "Person fainted at a bus stop in the heat."
        ];
        var closedResponders = new[] { ResponderEmail, "responder2@demo.example", "responder3@demo.example", "responder5@demo.example" };

        for (var i = 0; i < 26; i++)
        {
            var place = places[rng.Next(places.Length)];
            var cat = categories[rng.Next(categories.Length - 1)];
            var pri = (IncidentPriority)rng.Next(0, 4);
            var daysAgo = rng.Next(0, 28);
            var minutes = (daysAgo * 24 * 60) + rng.Next(130, 900);
            var status = i % 9 == 0 ? IncidentStatus.Rejected : i % 13 == 0 ? IncidentStatus.Cancelled
                : i % 3 == 0 ? IncidentStatus.Resolved : IncidentStatus.Closed;
            var rating = status is IncidentStatus.Closed or IncidentStatus.Resolved ? (int?)(rng.Next(0, 10) < 7 ? 5 : rng.Next(3, 5)) : null;

            var responder = i < 6 ? ResponderEmail : closedResponders[rng.Next(closedResponders.Length)];
            live.Add(new Spec(cat, pri, status, minutes, sampleText[rng.Next(sampleText.Length)], place.Name,
                place.Lat, place.Lon, i % 2 == 0 ? CitizenEmail : "citizen2@demo.example", responder,
                InDanger: pri >= IncidentPriority.High, AckAfter: rng.Next(1, 9), AcceptAfter: rng.Next(3, 12),
                ArriveAfter: rng.Next(8, 25), ResolveAfter: rng.Next(25, 70), Rating: rating,
                Comment: rating == 5 ? "Quick and calm. Thank you." : rating is not null ? "Helpful, but the wait felt long." : null));
        }

        foreach (var s in live.OrderByDescending(x => x.MinutesAgo))
            db.Incidents.Add(Build(s, now, byEmail, profiles, op, codes));

        foreach (var (email, availability) in new[]
                 {
                     ("responder3@demo.example", ResponderAvailability.Busy), ("responder2@demo.example", ResponderAvailability.Busy),
                     ("responder5@demo.example", ResponderAvailability.Busy), (ResponderEmail, ResponderAvailability.Available),
                     ("responder4@demo.example", ResponderAvailability.Available), ("responder6@demo.example", ResponderAvailability.OffDuty)
                 })
            profiles[byEmail[email].Id].Availability = availability;

        await db.SaveChangesAsync();

        var first = await db.Incidents.OrderBy(i => i.CreatedAtUtc).LastAsync();
        db.Notifications.AddRange(
            new Notification { UserId = op.Id, IncidentId = first.Id, Message = $"New {first.Priority} {first.Category} report {first.ReferenceCode} needs triage.", CreatedAtUtc = now.AddMinutes(-2) },
            new Notification { UserId = byEmail[CitizenEmail].Id, IncidentId = first.Id, Message = $"We received your report {first.ReferenceCode}. An operator will review it shortly.", CreatedAtUtc = now.AddMinutes(-2) });
        db.AuditLogs.Add(new AuditLog { Action = "DemoDataReset", Details = "Demo data (re)generated.", AtUtc = now });
        await db.SaveChangesAsync();
    }

    private static Incident Build(Spec s, DateTime now, Dictionary<string, AppUser> users,
        Dictionary<int, ResponderProfile> profiles, AppUser op, HashSet<string> codes)
    {
        var created = now.AddMinutes(-s.MinutesAgo);
        var reporter = users[s.Reporter];
        var codeRng = new Random(HashCode.Combine(s.MinutesAgo, s.Description.Length, s.Address.Length));
        string code;
        do { code = ReferenceCodes.New(created, codeRng); } while (!codes.Add(code));
        var inc = new Incident
        {
            ReferenceCode = code,
            Reporter = reporter,
            Category = s.Category,
            Priority = s.Priority,
            Status = s.Status,
            Description = s.Description,
            InDanger = s.InDanger,
            Latitude = s.Lat,
            Longitude = s.Lon,
            AddressText = s.Address,
            ContactPhone = reporter.PhoneNumber ?? "01000-000200",
            CreatedAtUtc = created
        };

        void Ev(IncidentEventType type, DateTime at, IncidentStatus? from, IncidentStatus? to, int? actor, string? note = null) =>
            inc.Events.Add(new IncidentEvent { Type = type, AtUtc = at, FromStatus = from, ToStatus = to, ActorId = actor, Note = note });

        Ev(IncidentEventType.Submitted, created, null, IncidentStatus.Submitted, reporter.Id, "Report submitted.");

        if (s.Status == IncidentStatus.Rejected)
        {
            inc.AcknowledgedAtUtc = created.AddMinutes(s.AckAfter);
            Ev(IncidentEventType.Rejected, inc.AcknowledgedAtUtc.Value, IncidentStatus.Submitted, IncidentStatus.Rejected, op.Id, "Duplicate of an existing report.");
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
        if (s.Status == IncidentStatus.Triaged || s.Responder is null) return inc;

        var responder = users[s.Responder];
        var profile = profiles[responder.Id];
        var offered = inc.AcknowledgedAtUtc.Value.AddMinutes(1);
        var accepted = created.AddMinutes(s.AckAfter + s.AcceptAfter);
        var assignment = new Assignment { Responder = profile, AssignedBy = op, OfferedAtUtc = offered };
        inc.Assignments.Add(assignment);
        Ev(IncidentEventType.Offered, offered, null, null, op.Id, $"Offered to {responder.FullName}.");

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

using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Web.Services;

public sealed record QueueFilter(string? Q = null, string View = "attention", IncidentPriority? Priority = null, IncidentCategory? Category = null, int Page = 1);

public sealed record QueueRow(
    int Id, string Reference, IncidentCategory Category, IncidentPriority Priority, IncidentStatus Status,
    DateTime CreatedAtUtc, string? Address, string ReporterName, string? ResponderName, bool Overdue);

public sealed record QueueSummary(int AwaitingTriage, int AwaitingDispatch, int InProgress, int Overdue, int AvailableResponders);

public sealed record ResponderOption(
    int ProfileId, string Name, ResponderUnit Unit, double? DistanceKm, bool MatchesCategory, string? LastSeen);

public sealed record MapIncident(int Id, string Reference, string Category, string Priority, string Status, double Lat, double Lon,
    string? Address, string Summary, DateTime CreatedAtUtc, bool Overdue, string? Responder);

public sealed record MapResponder(int Id, string Name, string Unit, string Availability, double Lat, double Lon, DateTime? SeenAtUtc, string? Job);

public sealed record MapSnapshot(IReadOnlyList<MapIncident> Incidents, IReadOnlyList<MapResponder> Responders, DateTime AsOfUtc);

public class DispatchService(AppDbContext db, IncidentLifecycle lifecycle, NotificationService notifications, EmergencySupport.Web.Api.DemoScope scope)
{
    public const int PageSize = 15;

    private IQueryable<ResponderProfile> ScopedResponders(IQueryable<ResponderProfile> q) => scope.Active ? q.Where(r => r.User.IsSample) : q;

    public Task<bool> InScopeAsync(int incidentId, CancellationToken ct = default) =>
        Scoped(db.Incidents.AsNoTracking()).AnyAsync(i => i.Id == incidentId, ct);

    private IQueryable<Incident> Scoped(IQueryable<Incident> q) =>
        scope.Active ? q.Where(i => i.Reporter.IsSample) : q;

    private static readonly IncidentStatus[] OpenStatuses =
        [IncidentStatus.Submitted, IncidentStatus.Triaged, IncidentStatus.Dispatched, IncidentStatus.EnRoute, IncidentStatus.OnScene];

    public async Task<Page<QueueRow>> QueueAsync(QueueFilter f, CancellationToken ct = default)
    {
        var query = Scoped(db.Incidents.AsNoTracking());
        var attention = new[] { IncidentStatus.Submitted, IncidentStatus.Triaged };
        var inProgress = new[] { IncidentStatus.Dispatched, IncidentStatus.EnRoute, IncidentStatus.OnScene };
        var finished = new[] { IncidentStatus.Resolved, IncidentStatus.Closed, IncidentStatus.Rejected, IncidentStatus.Cancelled };
        query = f.View switch
        {
            "open" => query.Where(i => OpenStatuses.Contains(i.Status)),
            "progress" => query.Where(i => inProgress.Contains(i.Status)),
            "finished" => query.Where(i => finished.Contains(i.Status)),
            "all" => query,
            _ => query.Where(i => attention.Contains(i.Status))
        };
        if (f.Priority is { } p) query = query.Where(i => i.Priority == p);
        if (f.Category is { } c) query = query.Where(i => i.Category == c);
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var term = f.Q.Trim();
            query = query.Where(i => i.ReferenceCode.Contains(term) || i.Description.Contains(term) ||
                                     (i.AddressText != null && i.AddressText.Contains(term)) || i.Reporter.FullName.Contains(term));
        }

        var total = await query.CountAsync(ct);
        var number = Math.Max(1, f.Page);
        var active = Assignment.ActiveStatuses;
        var finishedView = f.View is "finished" or "all";

        var ordered = finishedView
            ? query.OrderByDescending(i => i.CreatedAtUtc)
            : query.OrderByDescending(i => i.Priority == IncidentPriority.Critical ? 3 : i.Priority == IncidentPriority.High ? 2 : i.Priority == IncidentPriority.Medium ? 1 : 0)
                   .ThenBy(i => i.CreatedAtUtc);

        var rows = await ordered.Skip((number - 1) * PageSize).Take(PageSize).Select(i => new
        {
            i.Id, i.ReferenceCode, i.Category, i.Priority, i.Status, i.CreatedAtUtc, i.AddressText,
            Reporter = i.Reporter.FullName,
            Responder = i.Assignments.Where(a => active.Contains(a.Status)).Select(a => a.Responder.User.FullName).FirstOrDefault()
        }).ToListAsync(ct);

        var now = DateTime.UtcNow;
        var items = rows.Select(r => new QueueRow(r.Id, r.ReferenceCode, r.Category, r.Priority, r.Status, r.CreatedAtUtc, r.AddressText,
            r.Reporter, r.Responder, IsOverdue(r.Status, r.Priority, r.CreatedAtUtc, now))).ToList();
        return new Page<QueueRow>(items, number, PageSize, total);
    }

    public async Task<MapSnapshot> MapAsync(CancellationToken ct = default)
    {
        var active = Assignment.ActiveStatuses;
        var rows = await Scoped(db.Incidents.AsNoTracking())
            .Where(i => OpenStatuses.Contains(i.Status) && i.Latitude != null && i.Longitude != null)
            .Select(i => new
            {
                i.Id, i.ReferenceCode, i.Category, i.Priority, i.Status, i.Latitude, i.Longitude, i.AddressText, i.Description, i.CreatedAtUtc,
                Responder = i.Assignments.Where(a => active.Contains(a.Status)).Select(a => a.Responder.User.FullName).FirstOrDefault()
            }).ToListAsync(ct);

        var now = DateTime.UtcNow;
        var incidents = rows.Select(r => new MapIncident(r.Id, r.ReferenceCode, r.Category.ToString(), r.Priority.ToString(), r.Status.ToString(),
            r.Latitude!.Value, r.Longitude!.Value, r.AddressText, r.Description.Length > 140 ? r.Description[..137] + "..." : r.Description,
            r.CreatedAtUtc, IsOverdue(r.Status, r.Priority, r.CreatedAtUtc, now), r.Responder)).ToList();

        var responders = await ScopedResponders(db.ResponderProfiles.AsNoTracking())
            .Where(r => r.User.IsActive && r.LastLatitude != null && r.LastLongitude != null)
            .Select(r => new
            {
                r.Id, r.User.FullName, r.Unit, r.Availability, r.LastLatitude, r.LastLongitude, r.LastLocationAtUtc
            }).ToListAsync(ct);
        var jobs = await db.Assignments.AsNoTracking()
            .Where(a => active.Contains(a.Status) && a.Status != AssignmentStatus.Offered)
            .Select(a => new { a.ResponderId, a.Incident.ReferenceCode }).ToListAsync(ct);
        var jobBy = jobs.GroupBy(j => j.ResponderId).ToDictionary(g => g.Key, g => g.First().ReferenceCode);

        return new MapSnapshot(incidents,
            responders.Select(r => new MapResponder(r.Id, r.FullName, r.Unit.ToString(), r.Availability.ToString(),
                r.LastLatitude!.Value, r.LastLongitude!.Value, r.LastLocationAtUtc, jobBy.GetValueOrDefault(r.Id))).ToList(), now);
    }
    public static bool IsOverdue(IncidentStatus status, IncidentPriority priority, DateTime createdUtc, DateTime nowUtc) =>
        status == IncidentStatus.Submitted && nowUtc - createdUtc > PriorityAdvisor.AcknowledgeTarget(priority);

    public async Task<QueueSummary> SummaryAsync(CancellationToken ct = default)
    {
        var counts = await Scoped(db.Incidents.AsNoTracking()).GroupBy(i => i.Status).Select(g => new { Status = g.Key, N = g.Count() }).ToListAsync(ct);
        int Count(params IncidentStatus[] s) => counts.Where(c => s.Contains(c.Status)).Sum(c => c.N);
        var submitted = await Scoped(db.Incidents.AsNoTracking()).Where(i => i.Status == IncidentStatus.Submitted)
            .Select(i => new { i.Priority, i.CreatedAtUtc }).ToListAsync(ct);
        var now = DateTime.UtcNow;
        var overdue = submitted.Count(s => IsOverdue(IncidentStatus.Submitted, s.Priority, s.CreatedAtUtc, now));
        var available = await ScopedResponders(db.ResponderProfiles).CountAsync(r => r.Availability == ResponderAvailability.Available && r.User.IsActive, ct);
        return new QueueSummary(Count(IncidentStatus.Submitted), Count(IncidentStatus.Triaged),
            Count(IncidentStatus.Dispatched, IncidentStatus.EnRoute, IncidentStatus.OnScene), overdue, available);
    }

    public async Task<List<ResponderOption>> AvailableRespondersAsync(Incident incident, CancellationToken ct = default)
    {
        var profiles = await ScopedResponders(db.ResponderProfiles.AsNoTracking()).Include(r => r.User)
            .Where(r => r.Availability == ResponderAvailability.Available && r.User.IsActive && !db.Assignments.Any(x => x.ResponderId == r.Id && Assignment.ActiveStatuses.Contains(x.Status))).ToListAsync(ct);
        var preferred = PreferredUnits(incident.Category);
        var now = DateTime.UtcNow;

        return profiles.Select(r => new ResponderOption(
                r.Id, r.User.FullName, r.Unit,
                incident.HasLocation && r.LastLatitude.HasValue && r.LastLongitude.HasValue
                    ? Math.Round(Geo.DistanceKm(incident.Latitude!.Value, incident.Longitude!.Value, r.LastLatitude.Value, r.LastLongitude.Value), 1)
                    : null,
                preferred.Contains(r.Unit),
                r.LastLocationAtUtc.HasValue ? $"{(int)Math.Max(0, (now - r.LastLocationAtUtc.Value).TotalMinutes)} min ago" : null))
            .OrderByDescending(o => o.MatchesCategory).ThenBy(o => o.DistanceKm ?? double.MaxValue).ThenBy(o => o.Name).ToList();
    }

    public static ResponderUnit[] PreferredUnits(IncidentCategory c) => c switch
    {
        IncidentCategory.Medical => [ResponderUnit.Ambulance],
        IncidentCategory.Fire => [ResponderUnit.Fire],
        IncidentCategory.Police => [ResponderUnit.Police],
        IncidentCategory.Accident => [ResponderUnit.Ambulance, ResponderUnit.Rescue],
        IncidentCategory.Disaster => [ResponderUnit.Rescue, ResponderUnit.Fire],
        IncidentCategory.WaterRescue => [ResponderUnit.Rescue, ResponderUnit.Fire],
        IncidentCategory.WomenChildSafety or IncidentCategory.MissingPerson => [ResponderUnit.Police],
        _ => []
    };

    private Task<Incident?> LoadAsync(int id, CancellationToken ct) =>
        db.Incidents.Include(i => i.Events).Include(i => i.Assignments).ThenInclude(a => a.Responder).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(i => i.Id == id, ct);

    private static Result RequireOps(Actor a) =>
        a.IsOperations ? Result.Success() : Result.Failure(Fail.Forbidden, "Only operators can do that.");

    public async Task<Result> TriageAsync(Actor actor, int id, IncidentCategory category, IncidentPriority priority, string? note, CancellationToken ct = default)
    {
        if (!RequireOps(actor).Ok) return RequireOps(actor);
        var incident = await LoadAsync(id, ct);
        if (incident is null) return Result.Failure(Fail.NotFound, "Incident not found.");
        if (incident.Status is not (IncidentStatus.Submitted or IncidentStatus.Triaged))
            return Result.Failure(Fail.Invalid, "This incident can no longer be re-triaged.");

        var changes = new List<string>();
        if (incident.Category != category) { changes.Add($"category {incident.Category} → {category}"); incident.Category = category; }
        if (incident.Priority != priority) { changes.Add($"priority {incident.Priority} → {priority}"); incident.Priority = priority; }
        var detail = string.Join(", ", changes);
        if (!string.IsNullOrWhiteSpace(note)) detail = (detail.Length > 0 ? detail + ". " : "") + note.Trim();

        if (incident.Status == IncidentStatus.Submitted)
        {
            lifecycle.Move(incident, IncidentStatus.Triaged, IncidentEventType.Triaged, actor.Id, detail.Length > 0 ? detail : $"Confirmed as {priority}.");
            notifications.Add(incident, [incident.ReporterId], $"Your request {incident.ReferenceCode} was reviewed by an operator and is being coordinated.");
        }
        else if (changes.Count > 0 || !string.IsNullOrWhiteSpace(note))
        {
            lifecycle.AddEvent(incident, IncidentEventType.PriorityChanged, incident.Status, incident.Status, actor.Id, detail);
        }
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<Result> OfferAsync(Actor actor, int incidentId, int responderProfileId, CancellationToken ct = default)
    {
        if (!RequireOps(actor).Ok) return RequireOps(actor);
        var incident = await LoadAsync(incidentId, ct);
        if (incident is null) return Result.Failure(Fail.NotFound, "Incident not found.");
        if (incident.Status != IncidentStatus.Triaged)
            return Result.Failure(Fail.Invalid, incident.Status == IncidentStatus.Submitted
                ? "Triage the incident before dispatching a responder."
                : "This incident is not waiting for a responder.");
        if (incident.Assignments.Any(a => a.IsActive))
            return Result.Failure(Fail.Conflict, "A responder has already been offered or assigned.");

        var responder = await db.ResponderProfiles.Include(r => r.User).FirstOrDefaultAsync(r => r.Id == responderProfileId, ct);
        if (responder is null || !responder.User.IsActive || (scope.Active && !responder.User.IsSample)) return Result.Failure(Fail.NotFound, "Responder not found.");
        if (responder.Availability != ResponderAvailability.Available)
            return Result.Failure(Fail.Conflict, $"{responder.User.FullName} is not available right now.");

        incident.Assignments.Add(new Assignment { ResponderId = responder.Id, AssignedById = actor.Id, Status = AssignmentStatus.Offered, OfferedAtUtc = DateTime.UtcNow });
        lifecycle.AddEvent(incident, IncidentEventType.Offered, null, null, actor.Id, $"Offered to {responder.User.FullName} ({responder.Unit}).");
        notifications.Add(incident, [responder.UserId], $"New {incident.Priority} {incident.Category} assignment {incident.ReferenceCode} is waiting for your response.");
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<Result> UnassignAsync(Actor actor, int incidentId, string? reason, CancellationToken ct = default)
    {
        if (!RequireOps(actor).Ok) return RequireOps(actor);
        var incident = await LoadAsync(incidentId, ct);
        if (incident is null) return Result.Failure(Fail.NotFound, "Incident not found.");
        var assignment = incident.Assignments.FirstOrDefault(a => a.Status is AssignmentStatus.Offered or AssignmentStatus.Accepted or AssignmentStatus.EnRoute);
        if (assignment is null) return Result.Failure(Fail.Invalid, "There is no responder to remove (they may already be on scene).");

        var wasOffer = assignment.Status == AssignmentStatus.Offered;
        assignment.Status = AssignmentStatus.Cancelled;
        assignment.CompletedAtUtc = DateTime.UtcNow;
        if (!wasOffer) assignment.Responder.Availability = ResponderAvailability.Available;

        var note = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (wasOffer)
            lifecycle.AddEvent(incident, IncidentEventType.OfferCancelled, incident.Status, incident.Status, actor.Id, $"Offer to {assignment.Responder.User.FullName} withdrawn." + (note is null ? "" : " " + note));
        else
            lifecycle.Move(incident, IncidentStatus.Triaged, IncidentEventType.Unassigned, actor.Id, $"{assignment.Responder.User.FullName} was taken off this incident." + (note is null ? "" : " " + note));

        notifications.Add(incident, [assignment.Responder.UserId], $"{incident.ReferenceCode}: you were taken off this assignment by an operator.");
        if (!wasOffer) notifications.Add(incident, [incident.ReporterId], $"Your request {incident.ReferenceCode} is being re-assigned to another responder.");
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<Result> RejectAsync(Actor actor, int incidentId, string? reason, CancellationToken ct = default)
    {
        if (!RequireOps(actor).Ok) return RequireOps(actor);
        if (string.IsNullOrWhiteSpace(reason)) return Result.Failure(Fail.Invalid, "Add a short reason (for example: duplicate, false alarm).");
        var incident = await LoadAsync(incidentId, ct);
        if (incident is null) return Result.Failure(Fail.NotFound, "Incident not found.");
        if (!IncidentStateMachine.CanTransition(incident.Status, IncidentStatus.Rejected))
            return Result.Failure(Fail.Invalid, "Only incidents that have not been dispatched can be rejected.");

        var offer = incident.Assignments.FirstOrDefault(a => a.Status == AssignmentStatus.Offered);
        if (offer is not null)
        {
            offer.Status = AssignmentStatus.Cancelled;
            notifications.Add(incident, [offer.Responder.UserId], $"{incident.ReferenceCode} was closed by an operator. No action needed.");
        }
        lifecycle.Move(incident, IncidentStatus.Rejected, IncidentEventType.Rejected, actor.Id, reason);
        notifications.Add(incident, [incident.ReporterId], $"Your request {incident.ReferenceCode} was closed: {reason!.Trim()} If this is wrong, please report again or call your local emergency number.");
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<Result> CloseAsync(Actor actor, int incidentId, CancellationToken ct = default)
    {
        if (!RequireOps(actor).Ok) return RequireOps(actor);
        var incident = await LoadAsync(incidentId, ct);
        if (incident is null) return Result.Failure(Fail.NotFound, "Incident not found.");
        if (!lifecycle.Move(incident, IncidentStatus.Closed, IncidentEventType.Closed, actor.Id))
            return Result.Failure(Fail.Invalid, "Only resolved incidents can be closed.");
        notifications.Add(incident, [incident.ReporterId], $"Your request {incident.ReferenceCode} is now closed. Thank you for letting us help.");
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<Result> AddNoteAsync(Actor actor, int incidentId, string? note, CancellationToken ct = default)
    {
        if (!RequireOps(actor).Ok) return RequireOps(actor);
        if (string.IsNullOrWhiteSpace(note)) return Result.Failure(Fail.Invalid, "Write a note first.");
        var incident = await LoadAsync(incidentId, ct);
        if (incident is null) return Result.Failure(Fail.NotFound, "Incident not found.");
        lifecycle.AddEvent(incident, IncidentEventType.Note, incident.Status, incident.Status, actor.Id, note);
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<List<ResponderRow>> RespondersOverviewAsync(CancellationToken ct = default)
    {
        var active = Assignment.ActiveStatuses;
        var rows = await ScopedResponders(db.ResponderProfiles.AsNoTracking()).Where(r => r.User.IsActive).Select(r => new
        {
            r.Id, r.User.FullName, r.User.PhoneNumber, r.Unit, r.Availability, r.LastLocationAtUtc,
            Current = db.Assignments.Where(a => a.ResponderId == r.Id && active.Contains(a.Status)).Select(a => a.Incident.ReferenceCode).FirstOrDefault(),
            Completed = db.Assignments.Count(a => a.ResponderId == r.Id && a.Status == AssignmentStatus.Completed)
        }).ToListAsync(ct);
        return rows.Select(r => new ResponderRow(r.Id, r.FullName, r.PhoneNumber, r.Unit, r.Availability, r.Current, r.Completed, r.LastLocationAtUtc))
            .OrderBy(r => r.Availability).ThenBy(r => r.Name).ToList();
    }
}

public sealed record ResponderRow(int Id, string Name, string? Phone, ResponderUnit Unit, ResponderAvailability Availability,
    string? CurrentReference, int CompletedCount, DateTime? LastLocationAtUtc);

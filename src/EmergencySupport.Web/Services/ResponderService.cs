using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Web.Services;

public sealed record ResponderDashboard(
    ResponderProfile Profile, Assignment? Current, IReadOnlyList<Assignment> Offers, IReadOnlyList<Assignment> Recent, int CompletedCount);

public class ResponderService(AppDbContext db, IncidentLifecycle lifecycle, NotificationService notifications)
{
    private IQueryable<Assignment> WithIncident => db.Assignments
        .Include(a => a.Incident).ThenInclude(i => i.Reporter)
        .Include(a => a.Incident).ThenInclude(i => i.Events.OrderBy(e => e.AtUtc)).ThenInclude(e => e.Actor)
        .Include(a => a.Responder).ThenInclude(r => r.User);

    public async Task<ResponderDashboard?> DashboardAsync(int userId, CancellationToken ct = default)
    {
        var profile = await db.ResponderProfiles.Include(r => r.User).AsNoTracking().FirstOrDefaultAsync(r => r.UserId == userId, ct);
        if (profile is null) return null;

        var mine = await WithIncident.AsNoTracking().AsSplitQuery().Where(a => a.ResponderId == profile.Id)
            .OrderByDescending(a => a.OfferedAtUtc).Take(40).ToListAsync(ct);
        var current = mine.FirstOrDefault(a => a.Status is AssignmentStatus.Accepted or AssignmentStatus.EnRoute or AssignmentStatus.OnScene);
        var offers = mine.Where(a => a.Status == AssignmentStatus.Offered)
            .OrderByDescending(a => a.Incident.Priority).ThenBy(a => a.OfferedAtUtc).ToList();
        var recent = mine.Where(a => a.Status is AssignmentStatus.Completed or AssignmentStatus.Declined or AssignmentStatus.Cancelled).Take(6).ToList();
        var completed = await db.Assignments.CountAsync(a => a.ResponderId == profile.Id && a.Status == AssignmentStatus.Completed, ct);
        return new ResponderDashboard(profile, current, offers, recent, completed);
    }

    public async Task<Page<Assignment>> HistoryAsync(int userId, int page, CancellationToken ct = default)
    {
        const int size = 12;
        var q = db.Assignments.AsNoTracking().Include(a => a.Incident)
            .Where(a => a.Responder.UserId == userId && (a.Status == AssignmentStatus.Completed || a.Status == AssignmentStatus.Declined || a.Status == AssignmentStatus.Cancelled));
        var total = await q.CountAsync(ct);
        var number = Math.Max(1, page);
        var items = await q.OrderByDescending(a => a.OfferedAtUtc).Skip((number - 1) * size).Take(size).ToListAsync(ct);
        return new Page<Assignment>(items, number, size, total);
    }

    private async Task<Assignment?> OwnAsync(Actor actor, int assignmentId, CancellationToken ct) =>
        await db.Assignments.Include(a => a.Responder).ThenInclude(r => r.User)
            .Include(a => a.Incident).ThenInclude(i => i.Events)
            .FirstOrDefaultAsync(a => a.Id == assignmentId && a.Responder.UserId == actor.Id, ct);

    public async Task<Result> RespondAsync(Actor actor, int assignmentId, bool accept, string? reason, CancellationToken ct = default)
    {
        var a = await OwnAsync(actor, assignmentId, ct);
        if (a is null) return Result.Failure(Fail.NotFound, "Assignment not found.");
        if (a.Status != AssignmentStatus.Offered) return Result.Failure(Fail.Conflict, "This offer is no longer open.");
        var incident = a.Incident;
        var ops = await notifications.OperationsUserIdsAsync(ct);

        if (accept)
        {
            if (a.Responder.Availability == ResponderAvailability.OffDuty)
                return Result.Failure(Fail.Invalid, "Set yourself to Available before accepting.");
            if (!lifecycle.Move(incident, IncidentStatus.Dispatched, IncidentEventType.Accepted, actor.Id, $"{actor.Name} accepted."))
                return Result.Failure(Fail.Conflict, "This incident is no longer waiting for a responder.");
            a.Status = AssignmentStatus.Accepted;
            a.AcceptedAtUtc = DateTime.UtcNow;
            a.Responder.Availability = ResponderAvailability.Busy;
            notifications.Add(incident, [incident.ReporterId], $"{actor.Name} ({a.Responder.Unit}) accepted your request {incident.ReferenceCode} and will head to you.");
            notifications.Add(incident, ops, $"{actor.Name} accepted {incident.ReferenceCode}.");
        }
        else
        {
            a.Status = AssignmentStatus.Declined;
            a.CompletedAtUtc = DateTime.UtcNow;
            lifecycle.AddEvent(incident, IncidentEventType.Declined, incident.Status, incident.Status, actor.Id,
                $"{actor.Name} declined." + (string.IsNullOrWhiteSpace(reason) ? "" : " " + reason.Trim()));
            notifications.Add(incident, ops, $"{actor.Name} declined {incident.ReferenceCode}. It needs another responder.");
        }
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<Result> AdvanceAsync(Actor actor, int assignmentId, string? note, CancellationToken ct = default)
    {
        var a = await OwnAsync(actor, assignmentId, ct);
        if (a is null) return Result.Failure(Fail.NotFound, "Assignment not found.");
        var incident = a.Incident;
        var ops = await notifications.OperationsUserIdsAsync(ct);

        switch (a.Status)
        {
            case AssignmentStatus.Accepted:
                lifecycle.Move(incident, IncidentStatus.EnRoute, IncidentEventType.EnRoute, actor.Id, note);
                a.Status = AssignmentStatus.EnRoute;
                notifications.Add(incident, [incident.ReporterId], $"{actor.Name} is on the way for {incident.ReferenceCode}.");
                break;
            case AssignmentStatus.EnRoute:
                lifecycle.Move(incident, IncidentStatus.OnScene, IncidentEventType.OnScene, actor.Id, note);
                a.Status = AssignmentStatus.OnScene;
                a.ArrivedAtUtc = DateTime.UtcNow;
                notifications.Add(incident, [incident.ReporterId], $"{actor.Name} has arrived for {incident.ReferenceCode}.");
                break;
            case AssignmentStatus.OnScene:
                lifecycle.Move(incident, IncidentStatus.Resolved, IncidentEventType.Resolved, actor.Id, note);
                a.Status = AssignmentStatus.Completed;
                a.CompletedAtUtc = DateTime.UtcNow;
                a.Responder.Availability = ResponderAvailability.Available;
                notifications.Add(incident, [incident.ReporterId], $"Your request {incident.ReferenceCode} was resolved. Please tell us how it went.");
                notifications.Add(incident, ops, $"{actor.Name} resolved {incident.ReferenceCode}.");
                break;
            default:
                return Result.Failure(Fail.Invalid, "Nothing to update on this assignment.");
        }
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<Result> SetAvailabilityAsync(Actor actor, ResponderAvailability value, CancellationToken ct = default)
    {
        if (value == ResponderAvailability.Busy) return Result.Failure(Fail.Invalid, "Busy is set automatically when you accept an assignment.");
        var profile = await db.ResponderProfiles.FirstOrDefaultAsync(r => r.UserId == actor.Id, ct);
        if (profile is null) return Result.Failure(Fail.NotFound, "Responder profile not found.");
        var hasActive = await db.Assignments.AnyAsync(a => a.ResponderId == profile.Id &&
            (a.Status == AssignmentStatus.Accepted || a.Status == AssignmentStatus.EnRoute || a.Status == AssignmentStatus.OnScene), ct);
        if (hasActive) return Result.Failure(Fail.Conflict, "Finish your current assignment before changing availability.");
        profile.Availability = value;
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<Result> UpdateLocationAsync(Actor actor, double lat, double lon, CancellationToken ct = default)
    {
        if (!Geo.IsValid(lat, lon)) return Result.Failure(Fail.Invalid, "That location is not valid.");
        var profile = await db.ResponderProfiles.FirstOrDefaultAsync(r => r.UserId == actor.Id, ct);
        if (profile is null) return Result.Failure(Fail.NotFound, "Responder profile not found.");
        profile.LastLatitude = lat;
        profile.LastLongitude = lon;
        profile.LastLocationAtUtc = DateTime.UtcNow;
        return await lifecycle.SaveAsync(ct);
    }
}

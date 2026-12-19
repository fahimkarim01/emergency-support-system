using System.ComponentModel.DataAnnotations;
using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Web.Services;

public sealed class ReportInput
{
    [Required(ErrorMessage = "Choose what is happening.")]
    public IncidentCategory? Category { get; set; }

    public bool InDanger { get; set; }

    [Required(ErrorMessage = "Describe the situation so responders know what to expect."),
     StringLength(2000, MinimumLength = 10, ErrorMessage = "Please write at least 10 characters.")]
    public string Description { get; set; } = "";

    [StringLength(300)]
    public string? AddressText { get; set; }

    [StringLength(40)] public string? Division { get; set; }
    [StringLength(40)] public string? District { get; set; }

    [Range(-90, 90)] public double? Latitude { get; set; }
    [Range(-180, 180)] public double? Longitude { get; set; }

    [Required(ErrorMessage = "A phone number lets responders reach you."),
     StringLength(30, MinimumLength = 6, ErrorMessage = "Enter a valid phone number."),
     RegularExpression(@"^[0-9+\-\s()]+$", ErrorMessage = "Use digits, spaces, + or - only.")]
    public string ContactPhone { get; set; } = "";
}

public sealed record IncidentListItem(
    int Id, string Reference, IncidentCategory Category, IncidentPriority Priority, IncidentStatus Status,
    DateTime CreatedAtUtc, string? Address, string Summary);

public class IncidentService(AppDbContext db, IncidentLifecycle lifecycle, NotificationService notifications)
{
    public const int PageSize = 10;

    public async Task<Result<Incident>> CreateAsync(Actor actor, ReportInput input, CancellationToken ct = default)
    {
        if (actor.Role != Roles.Citizen)
            return Result<Incident>.Failure(Fail.Forbidden, "Only citizen accounts can report an emergency.");
        if (input.Category is null)
            return Result<Incident>.Failure(Fail.Invalid, "Choose what is happening.");
        if (string.IsNullOrWhiteSpace(input.AddressText) && !(input.Latitude.HasValue && input.Longitude.HasValue))
            return Result<Incident>.Failure(Fail.Invalid, "Share your location or type an address so help can find you.");
        if (input.Latitude.HasValue != input.Longitude.HasValue || !Geo.IsValid(input.Latitude ?? 0, input.Longitude ?? 0))
            return Result<Incident>.Failure(Fail.Invalid, "That location is not valid.");

        var now = DateTime.UtcNow;
        string code;
        do { code = ReferenceCodes.New(now); } while (await db.Incidents.AnyAsync(i => i.ReferenceCode == code, ct));

        var incident = new Incident
        {
            ReferenceCode = code,
            ReporterId = actor.Id,
            Category = input.Category.Value,
            InDanger = input.InDanger,
            Priority = PriorityAdvisor.Suggest(input.Category.Value, input.InDanger),
            Status = IncidentStatus.Submitted,
            Description = input.Description.Trim(),
            AddressText = string.IsNullOrWhiteSpace(input.AddressText) ? null : input.AddressText.Trim(),
            Division = string.IsNullOrWhiteSpace(input.Division) ? null : input.Division.Trim(),
            District = string.IsNullOrWhiteSpace(input.District) ? null : input.District.Trim(),
            Latitude = input.Latitude,
            Longitude = input.Longitude,
            ContactPhone = input.ContactPhone.Trim(),
            CreatedAtUtc = now
        };
        lifecycle.AddEvent(incident, IncidentEventType.Submitted, null, IncidentStatus.Submitted, actor.Id, "Report submitted.");
        db.Incidents.Add(incident);
        await db.SaveChangesAsync(ct);

        var ops = await notifications.OperationsUserIdsAsync(ct);
        notifications.Add(ops, $"New {incident.Priority} {incident.Category} report {incident.ReferenceCode} needs triage.", incident.Id);
        notifications.Add([actor.Id], $"We received your report {incident.ReferenceCode}. An operator will review it shortly.", incident.Id);
        await db.SaveChangesAsync(ct);
        return Result<Incident>.Success(incident);
    }

    public async Task<Page<IncidentListItem>> ListForReporterAsync(int reporterId, string? view, string? q, int page, CancellationToken ct = default)
    {
        var query = db.Incidents.AsNoTracking().Where(i => i.ReporterId == reporterId);
        query = view switch
        {
            "open" => query.Where(i => i.Status == IncidentStatus.Submitted || i.Status == IncidentStatus.Triaged ||
                                       i.Status == IncidentStatus.Dispatched || i.Status == IncidentStatus.EnRoute || i.Status == IncidentStatus.OnScene),
            "done" => query.Where(i => i.Status == IncidentStatus.Resolved || i.Status == IncidentStatus.Closed),
            _ => query
        };
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(i => i.ReferenceCode.Contains(term) || i.Description.Contains(term) || (i.AddressText != null && i.AddressText.Contains(term)));
        }
        var total = await query.CountAsync(ct);
        var number = Math.Max(1, page);
        var rows = await query.OrderByDescending(i => i.CreatedAtUtc).Skip((number - 1) * PageSize).Take(PageSize)
            .Select(i => new { i.Id, i.ReferenceCode, i.Category, i.Priority, i.Status, i.CreatedAtUtc, i.AddressText, i.Description }).ToListAsync(ct);
        var items = rows.Select(i => new IncidentListItem(i.Id, i.ReferenceCode, i.Category, i.Priority, i.Status, i.CreatedAtUtc, i.AddressText,
            i.Description.Length > 110 ? i.Description[..110].TrimEnd() + "…" : i.Description)).ToList();
        return new Page<IncidentListItem>(items, number, PageSize, total);
    }

    public async Task<Result<Incident>> GetAsync(Actor actor, int id, CancellationToken ct = default)
    {
        var incident = await db.Incidents.AsSplitQuery()
            .Include(i => i.Reporter)
            .Include(i => i.Events.OrderBy(e => e.AtUtc)).ThenInclude(e => e.Actor)
            .Include(i => i.Assignments).ThenInclude(a => a.Responder).ThenInclude(r => r.User)
            .Include(i => i.Feedback)
            .FirstOrDefaultAsync(i => i.Id == id, ct);

        if (incident is null || !IncidentAccess.CanView(actor, incident))
            return Result<Incident>.Failure(Fail.NotFound, "We could not find that request.");
        return Result<Incident>.Success(incident);
    }

    public async Task<Result> CancelAsync(Actor actor, int id, string? reason, CancellationToken ct = default)
    {
        var incident = await db.Incidents.Include(i => i.Events).Include(i => i.Assignments).ThenInclude(a => a.Responder)
            .FirstOrDefaultAsync(i => i.Id == id && i.ReporterId == actor.Id, ct);
        if (incident is null) return Result.Failure(Fail.NotFound, "We could not find that request.");
        if (!IncidentStateMachine.ReporterCanCancel(incident.Status))
            return Result.Failure(Fail.Invalid, "A responder is already on this. Please call the operator to change it.");

        var offer = incident.Assignments.FirstOrDefault(a => a.Status == AssignmentStatus.Offered);
        if (offer is not null)
        {
            offer.Status = AssignmentStatus.Cancelled;
            notifications.Add(incident, [offer.Responder.UserId], $"{incident.ReferenceCode} was cancelled by the reporter. You are free.");
        }
        lifecycle.Move(incident, IncidentStatus.Cancelled, IncidentEventType.Cancelled, actor.Id, string.IsNullOrWhiteSpace(reason) ? "Cancelled by the reporter." : reason);
        notifications.Add(incident, await notifications.OperationsUserIdsAsync(ct), $"{incident.ReferenceCode} was cancelled by the reporter.");
        return await lifecycle.SaveAsync(ct);
    }

    public async Task<Result> LeaveFeedbackAsync(Actor actor, int id, int rating, string? comment, CancellationToken ct = default)
    {
        if (rating is < 1 or > 5) return Result.Failure(Fail.Invalid, "Choose a rating from 1 to 5.");
        var incident = await db.Incidents.Include(i => i.Feedback).FirstOrDefaultAsync(i => i.Id == id && i.ReporterId == actor.Id, ct);
        if (incident is null) return Result.Failure(Fail.NotFound, "We could not find that request.");
        if (incident.Status is not (IncidentStatus.Resolved or IncidentStatus.Closed))
            return Result.Failure(Fail.Invalid, "You can leave feedback once the request is resolved.");
        if (incident.Feedback is not null) return Result.Failure(Fail.Conflict, "Thank you, feedback was already recorded for this request.");

        db.Feedback.Add(new Feedback
        {
            IncidentId = incident.Id,
            ReporterId = actor.Id,
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim()[..Math.Min(comment.Trim().Length, 1000)],
            CreatedAtUtc = DateTime.UtcNow
        });
        return await lifecycle.SaveAsync(ct);
    }
}

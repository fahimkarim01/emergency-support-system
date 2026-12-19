using System.ComponentModel.DataAnnotations;
using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EmergencySupport.Web.Api;

public sealed record PageDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
public sealed record EventDto(string Type, DateTime At, string? Actor, string? Note);
public sealed record ResponderView(string Name, string Unit, string Status, string? Phone, double? Lat, double? Lon, DateTime? SeenAt);
public sealed record FeedbackDto(int Rating, string? Comment);
public sealed record AssignmentRef(int Id, string Status);
public sealed record IncidentDetail(
    int Id, string Reference, string Category, string Priority, string Status, DateTime CreatedAt, string Description, bool InDanger,
    string? Address, string? Division, string? District, double? Lat, double? Lon, string? ContactPhone, string? ReporterName,
    IReadOnlyList<EventDto> Timeline, ResponderView? Responder, AssignmentRef? Assignment, bool CanCancel, bool CanFeedback, FeedbackDto? Feedback,
    bool Overdue, int AckTargetSeconds, bool CanTriage, bool CanOffer, IReadOnlyList<ResponderOption>? Options, string SuggestedPriority);

public sealed record ReportBody(IncidentCategory? Category, bool InDanger, string Description, string? AddressText, string? Division, string? District,
    double? Latitude, double? Longitude, string ContactPhone);
public sealed record ReasonBody(string? Reason);
public sealed record RatingBody(int Rating, string? Comment);
public sealed record TriageBody(IncidentCategory Category, IncidentPriority Priority, string? Note);
public sealed record OfferBody(int ResponderId);
public sealed record NoteBody(string? Note);
public sealed record RespondBody(bool Accept, string? Reason);
public sealed record AvailabilityBody(ResponderAvailability Value);
public sealed record LocationBody(double Lat, double Lon);

public abstract class DetailApi(IncidentService incidents, DispatchService dispatch, DemoScope scope) : ApiBase
{
    protected DispatchService Dispatch => dispatch;

    private static readonly IncidentEventType[] PublicTypes =
    [
        IncidentEventType.Submitted, IncidentEventType.Triaged, IncidentEventType.Accepted, IncidentEventType.EnRoute,
        IncidentEventType.OnScene, IncidentEventType.Resolved, IncidentEventType.Closed, IncidentEventType.Rejected, IncidentEventType.Cancelled
    ];

    protected async Task<IncidentDetail?> LoadDetailAsync(int id, CancellationToken ct)
    {
        var actor = Me;
        var r = await incidents.GetAsync(actor, id, ct);
        if (!r.Ok) return null;
        var i = r.Value!;
        if (scope.Active && actor.IsOperations && !i.Reporter.IsSample) return null;

        var staff = actor.Role != Roles.Citizen;
        var ops = actor.IsOperations;
        var active = i.Assignments.FirstOrDefault(a => a.IsActive);
        var mine = actor.Role == Roles.Responder
            ? i.Assignments.Where(a => a.Responder.UserId == actor.Id).OrderByDescending(a => a.OfferedAtUtc).FirstOrDefault() : null;
        var shown = mine ?? active;

        var events = i.Events.Where(e => staff || PublicTypes.Contains(e.Type)).OrderBy(e => e.AtUtc)
            .Select(e =>
            {
                var showNote = !string.IsNullOrWhiteSpace(e.Note) &&
                               (ops || e.Type is IncidentEventType.Note or IncidentEventType.Rejected or IncidentEventType.Cancelled or IncidentEventType.Declined);
                var who = e.Actor is null ? null
                    : staff ? e.Actor.FullName
                    : e.Type is IncidentEventType.Accepted or IncidentEventType.EnRoute or IncidentEventType.OnScene or IncidentEventType.Resolved
                        ? e.Actor.FullName.Split(' ')[0] : null;
                return new EventDto(e.Type.ToString(), e.AtUtc, who, showNote ? e.Note : null);
            }).ToList();

        ResponderView? responder = null;
        if (active is not null && active.Status != AssignmentStatus.Offered)
        {
            var p = active.Responder;
            responder = new ResponderView(staff ? p.User.FullName : p.User.FullName.Split(' ')[0], p.Unit.ToString(), active.Status.ToString(),
                ops || actor.Role == Roles.Citizen ? p.User.PhoneNumber : null, p.LastLatitude, p.LastLongitude, p.LastLocationAtUtc);
        }

        var open = i.Status == IncidentStatus.Triaged && !i.Assignments.Any(a => a.IsActive);
        var options = ops && open ? await dispatch.AvailableRespondersAsync(i, ct) : null;
        var reporterCanSeePhone = staff || i.ReporterId == actor.Id;
        return new IncidentDetail(
            i.Id, i.ReferenceCode, i.Category.ToString(), i.Priority.ToString(), i.Status.ToString(), i.CreatedAtUtc, i.Description, i.InDanger,
            i.AddressText, i.Division, i.District, i.Latitude, i.Longitude, reporterCanSeePhone ? i.ContactPhone : null, staff ? i.Reporter.FullName : null,
            events, responder, shown is null ? null : new AssignmentRef(shown.Id, shown.Status.ToString()),
            actor.Role == Roles.Citizen && IncidentStateMachine.ReporterCanCancel(i.Status),
            actor.Role == Roles.Citizen && i.Status is IncidentStatus.Resolved or IncidentStatus.Closed && i.Feedback is null,
            i.Feedback is null ? null : new FeedbackDto(i.Feedback.Rating, i.Feedback.Comment),
            DispatchService.IsOverdue(i.Status, i.Priority, i.CreatedAtUtc, DateTime.UtcNow),
            (int)PriorityAdvisor.AcknowledgeTarget(i.Priority).TotalSeconds,
            ops && i.Status is IncidentStatus.Submitted or IncidentStatus.Triaged, ops && open, options,
            PriorityAdvisor.Suggest(i.Category, i.InDanger).ToString());
    }
}

[Authorize(Roles = Roles.Citizen)]
[Route("api/v1")]
public class CitizenApi(IncidentService incidents, DispatchService dispatch, DemoScope scope, LiveSignal live) : DetailApi(incidents, dispatch, scope)
{
    private readonly IncidentService svc = incidents;

    [HttpGet("incidents")]
    public async Task<PageDto<IncidentListItem>> List([FromQuery] string? view, [FromQuery] string? q, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        var p = await svc.ListForReporterAsync(Me.Id, view, q, page, ct);
        return new PageDto<IncidentListItem>(p.Items, p.Number, p.Size, p.Total);
    }

    [HttpPost("incidents"), EnableRateLimiting("report")]
    public async Task<IActionResult> Create(ReportBody b, CancellationToken ct)
    {
        var input = new ReportInput
        {
            Category = b.Category, InDanger = b.InDanger, Description = b.Description ?? "", AddressText = b.AddressText, Division = b.Division,
            District = b.District, Latitude = b.Latitude, Longitude = b.Longitude, ContactPhone = b.ContactPhone ?? ""
        };
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return Problem(400, "invalid", errors[0].ErrorMessage ?? "Check the details and try again.");
        var r = await svc.CreateAsync(Me, input, ct);
        if (!r.Ok) return Problem(r);
        await live.ChangedAsync();
        return Ok(new { id = r.Value!.Id, reference = r.Value.ReferenceCode });
    }

    [HttpGet("incidents/{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) =>
        await LoadDetailAsync(id, ct) is { } d ? Ok(d) : Problem(404, "not_found", "We could not find that request.");

    [HttpPost("incidents/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, ReasonBody b, CancellationToken ct)
    {
        var r = await svc.CancelAsync(Me, id, b.Reason, ct);
        if (r.Ok) await live.ChangedAsync();
        return Done(r);
    }

    [HttpPost("incidents/{id:int}/feedback")]
    public async Task<IActionResult> Feedback(int id, RatingBody b, CancellationToken ct)
    {
        var r = await svc.LeaveFeedbackAsync(Me, id, b.Rating, b.Comment, ct);
        if (r.Ok) await live.ChangedAsync();
        return Done(r);
    }
}

[Authorize(Policy = "Operations")]
[Route("api/v1/operator")]
public class OperatorApi(IncidentService incidents, DispatchService dispatch, DemoScope scope, LiveSignal live) : DetailApi(incidents, dispatch, scope)
{
    [HttpGet("queue")]
    public async Task<PageDto<QueueRow>> Queue([FromQuery] string? q, [FromQuery] string? view, [FromQuery] IncidentPriority? priority,
        [FromQuery] IncidentCategory? category, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        var p = await Dispatch.QueueAsync(new QueueFilter(q, view ?? "attention", priority, category, page), ct);
        return new PageDto<QueueRow>(p.Items, p.Number, p.Size, p.Total);
    }

    [HttpGet("summary")] public Task<QueueSummary> Summary(CancellationToken ct) => Dispatch.SummaryAsync(ct);
    [HttpGet("map")] public Task<MapSnapshot> Map(CancellationToken ct) => Dispatch.MapAsync(ct);
    [HttpGet("responders")] public Task<List<ResponderRow>> Responders(CancellationToken ct) => Dispatch.RespondersOverviewAsync(ct);

    [HttpGet("incidents/{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) =>
        await LoadDetailAsync(id, ct) is { } d ? Ok(d) : Problem(404, "not_found", "We could not find that request.");

    private async Task<IActionResult> Then(int id, Func<Task<Result>> act, CancellationToken ct)
    {
        if (!await Dispatch.InScopeAsync(id, ct)) return Problem(404, "not_found", "We could not find that request.");
        var r = await act();
        if (r.Ok) await live.ChangedAsync();
        return Done(r);
    }

    [HttpPost("incidents/{id:int}/triage")] public async Task<IActionResult> Triage(int id, TriageBody b, CancellationToken ct) => await Then(id, () => Dispatch.TriageAsync(Me, id, b.Category, b.Priority, b.Note, ct), ct);
    [HttpPost("incidents/{id:int}/offer")] public async Task<IActionResult> Offer(int id, OfferBody b, CancellationToken ct) => await Then(id, () => Dispatch.OfferAsync(Me, id, b.ResponderId, ct), ct);
    [HttpPost("incidents/{id:int}/unassign")] public async Task<IActionResult> Unassign(int id, ReasonBody b, CancellationToken ct) => await Then(id, () => Dispatch.UnassignAsync(Me, id, b.Reason, ct), ct);
    [HttpPost("incidents/{id:int}/reject")] public async Task<IActionResult> Reject(int id, ReasonBody b, CancellationToken ct) => await Then(id, () => Dispatch.RejectAsync(Me, id, b.Reason, ct), ct);
    [HttpPost("incidents/{id:int}/close")] public async Task<IActionResult> Close(int id, CancellationToken ct) => await Then(id, () => Dispatch.CloseAsync(Me, id, ct), ct);
    [HttpPost("incidents/{id:int}/note")] public async Task<IActionResult> Note(int id, NoteBody b, CancellationToken ct) => await Then(id, () => Dispatch.AddNoteAsync(Me, id, b.Note, ct), ct);
}

public sealed record JobBrief(int AssignmentId, string Status, DateTime OfferedAt, int IncidentId, string Reference, string Category, string Priority,
    string IncidentStatus, string? Address, string? District, string Description, double? Lat, double? Lon, string Phone, string Reporter, bool InDanger, DateTime CreatedAt);
public sealed record ResponderHome(string Name, string Unit, string Availability, JobBrief? Current, IReadOnlyList<JobBrief> Offers, IReadOnlyList<JobBrief> Recent, int Completed);

[Authorize(Roles = Roles.Responder)]
[Route("api/v1/responder")]
public class ResponderApi(ResponderService responders, LiveSignal live) : ApiBase
{
    private static JobBrief Brief(Assignment a) => new(a.Id, a.Status.ToString(), a.OfferedAtUtc, a.IncidentId, a.Incident.ReferenceCode, a.Incident.Category.ToString(),
        a.Incident.Priority.ToString(), a.Incident.Status.ToString(), a.Incident.AddressText, a.Incident.District, a.Incident.Description, a.Incident.Latitude,
        a.Incident.Longitude, a.Incident.ContactPhone, a.Incident.Reporter.FullName, a.Incident.InDanger, a.Incident.CreatedAtUtc);

    [HttpGet("home")]
    public async Task<IActionResult> Home(CancellationToken ct)
    {
        var d = await responders.DashboardAsync(Me.Id, ct);
        if (d is null) return Problem(404, "no_profile", "No responder profile.");
        return Ok(new ResponderHome(Me.Name, d.Profile.Unit.ToString(), d.Profile.Availability.ToString(),
            d.Current is null ? null : Brief(d.Current), d.Offers.Select(Brief).ToList(), d.Recent.Select(Brief).ToList(), d.CompletedCount));
    }

    [HttpGet("history")]
    public async Task<PageDto<JobBrief>> History([FromQuery] int page = 1, CancellationToken ct = default)
    {
        var p = await responders.HistoryAsync(Me.Id, page, ct);
        return new PageDto<JobBrief>(p.Items.Select(Brief).ToList(), p.Number, p.Size, p.Total);
    }

    private async Task<IActionResult> Then(Result r)
    {
        if (r.Ok) await live.ChangedAsync();
        return Done(r);
    }

    [HttpPost("assignments/{id:int}/respond")] public async Task<IActionResult> Respond(int id, RespondBody b, CancellationToken ct) => await Then(await responders.RespondAsync(Me, id, b.Accept, b.Reason, ct));
    [HttpPost("assignments/{id:int}/advance")] public async Task<IActionResult> Advance(int id, NoteBody b, CancellationToken ct) => await Then(await responders.AdvanceAsync(Me, id, b.Note, ct));
    [HttpPost("availability")] public async Task<IActionResult> Availability(AvailabilityBody b, CancellationToken ct) => await Then(await responders.SetAvailabilityAsync(Me, b.Value, ct));
    [HttpPost("location")] public async Task<IActionResult> Location(LocationBody b, CancellationToken ct) => await Then(await responders.UpdateLocationAsync(Me, b.Lat, b.Lon, ct));
}

[Authorize]
[Route("api/v1/notifications")]
public class NotificationsApi(NotificationService notifications) : ApiBase
{
    public sealed record Summary(int Unread, IReadOnlyList<NotificationItem> Latest);

    [HttpGet("summary")]
    public async Task<Summary> Get(CancellationToken ct) => new(await notifications.UnreadCountAsync(Me.Id, ct), await notifications.LatestAsync(Me.Id, 8, ct));

    [HttpGet]
    public async Task<PageDto<NotificationItem>> List([FromQuery] bool unread = false, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        var p = await notifications.PageAsync(Me.Id, unread, page, 20, ct);
        return new PageDto<NotificationItem>(p.Items, p.Number, p.Size, p.Total);
    }

    [HttpPost("{id:int}/read")] public async Task<IActionResult> Read(int id, CancellationToken ct) { await notifications.MarkReadAsync(Me.Id, id, ct); return NoContent(); }
    [HttpPost("read-all")] public async Task<IActionResult> ReadAll(CancellationToken ct) { await notifications.MarkAllReadAsync(Me.Id, ct); return NoContent(); }
}

public sealed record StaffBody(string Email, string FullName, string Role, ResponderUnit? Unit);
public sealed record ActiveBody(bool Active);
public sealed record RoleBody(string Role, ResponderUnit? Unit);
public sealed record Counted(string Label, int Count);
public sealed record ReportDto(int Days, int Total, int Open, int Finished, double? AckMinutes, double? DispatchMinutes, double? ResolveMinutes, double? AverageRating, int RatingCount,
    IReadOnlyList<Counted> ByCategory, IReadOnlyList<Counted> ByPriority, IReadOnlyList<Counted> ByStatus, IReadOnlyList<Counted> PerDay, IReadOnlyList<ResponderStat> Responders);
public sealed record AuditDto(DateTime At, string? Actor, string Action, string? Details);

[Authorize(Roles = Roles.Admin)]
[Route("api/v1/admin")]
public class AdminApi(AnalyticsService analytics, UserAdminService userAdmin) : ApiBase
{
    [HttpGet("report")]
    public async Task<ReportDto> Report([FromQuery] int days = 30, CancellationToken ct = default)
    {
        var r = await analytics.SummaryAsync(days, ct);
        static IReadOnlyList<Counted> C(IReadOnlyList<(string Label, int Count)> l) => l.Select(x => new Counted(x.Label, x.Count)).ToList();
        return new ReportDto(r.Days, r.Total, r.Open, r.Finished, r.MedianAcknowledge?.TotalMinutes, r.MedianDispatch?.TotalMinutes, r.MedianResolve?.TotalMinutes,
            r.AverageRating, r.RatingCount, C(r.ByCategory), C(r.ByPriority), C(r.ByStatus), C(r.PerDay), r.Responders);
    }

    [HttpGet("users")]
    public async Task<PageDto<UserRow>> Users([FromQuery] string? q, [FromQuery] string? role, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        var p = await userAdmin.ListAsync(q, role, page, ct);
        return new PageDto<UserRow>(p.Items, p.Number, p.Size, p.Total);
    }

    private IActionResult? Guard() => User.HasClaim(DemoScope.Claim, "1")
        ? Problem(403, "demo_readonly", "Account changes are turned off in the public demo.") : null;

    [HttpPost("users")]
    public async Task<IActionResult> Create(StaffBody b, CancellationToken ct)
    {
        if (Guard() is { } g) return g;
        var r = await userAdmin.CreateStaffAsync(Me, b.Email, b.FullName, b.Role, b.Unit, ct);
        return r.Ok ? Ok(r.Value) : Problem(r);
    }

    [HttpPost("users/{id:int}/active")] public async Task<IActionResult> SetActive(int id, ActiveBody b, CancellationToken ct) => Guard() ?? Done(await userAdmin.SetActiveAsync(Me, id, b.Active, ct));
    [HttpPost("users/{id:int}/role")] public async Task<IActionResult> ChangeRole(int id, RoleBody b, CancellationToken ct) => Guard() ?? Done(await userAdmin.ChangeRoleAsync(Me, id, b.Role, b.Unit, ct));

    [HttpPost("users/{id:int}/reset-password")]
    public async Task<IActionResult> Reset(int id)
    {
        if (Guard() is { } g) return g;
        var r = await userAdmin.ResetPasswordAsync(Me, id);
        return r.Ok ? Ok(r.Value) : Problem(r);
    }

    [HttpGet("audit")]
    public async Task<PageDto<AuditDto>> Audit([FromQuery] int page = 1, CancellationToken ct = default)
    {
        var p = await userAdmin.AuditAsync(page, ct);
        return new PageDto<AuditDto>(p.Items.Select(a => new AuditDto(a.AtUtc, a.Actor?.FullName, a.Action, a.Details)).ToList(), p.Number, p.Size, p.Total);
    }
}

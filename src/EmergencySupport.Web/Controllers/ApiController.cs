using EmergencySupport.Core;
using EmergencySupport.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmergencySupport.Web.Controllers.Api;

[ApiController, Route("api/v1"), Authorize]
[Produces("application/json")]
public class ApiController(IncidentService incidents, DispatchService dispatch, NotificationService notifications) : ControllerBase
{
    public sealed record NotificationSummary(int Unread, IReadOnlyList<NotificationItem> Latest);
    public sealed record IncidentDto(int Id, string Reference, string Category, string Priority, string Status, DateTime CreatedAtUtc, string? Address, string Description, bool HasLocation);
    public sealed record PageDto<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

    [HttpGet("notifications/summary")]
    public async Task<NotificationSummary> Notifications(CancellationToken ct)
    {
        var me = Actor.From(User);
        return new NotificationSummary(await notifications.UnreadCountAsync(me.Id, ct), await notifications.LatestAsync(me.Id, 6, ct));
    }

    [HttpGet("operator/summary"), Authorize(Policy = "Operations")]
    public Task<QueueSummary> OperatorSummary(CancellationToken ct) => dispatch.SummaryAsync(ct);

    [HttpGet("operator/map"), Authorize(Policy = "Operations")]
    public Task<MapSnapshot> OperatorMap(CancellationToken ct) => dispatch.MapAsync(ct);

    [HttpGet("incidents"), Authorize(Roles = Roles.Citizen)]
    public async Task<PageDto<IncidentListItem>> MyIncidents([FromQuery] string? view, [FromQuery] string? q, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        var p = await incidents.ListForReporterAsync(Actor.From(User).Id, view, q, page, ct);
        return new PageDto<IncidentListItem>(p.Items, p.Number, p.Size, p.Total);
    }

    [HttpGet("incidents/{id:int}")]
    public async Task<ActionResult<IncidentDto>> Incident(int id, CancellationToken ct)
    {
        var r = await incidents.GetAsync(Actor.From(User), id, ct);
        if (!r.Ok) return NotFound(new ProblemDetails { Status = 404, Title = "Not found" });
        var i = r.Value!;
        return new IncidentDto(i.Id, i.ReferenceCode, i.Category.ToString(), i.Priority.ToString(), i.Status.ToString(), i.CreatedAtUtc, i.AddressText, i.Description, i.HasLocation);
    }
}

using EmergencySupport.Core;
using EmergencySupport.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Web.Api;

public sealed record PublicStats(int Reports, int Helped, double? AverageResponseMinutes, int Responders, int Districts, double? Rating, DateTime AsOfUtc);
public sealed record RecentItem(string Category, string? Division, string? District, string Status, DateTime AtUtc);

[AllowAnonymous]
[Route("api/v1")]
public class MetaApi(AppDbContext db) : ApiBase
{
    [HttpGet("meta/locations")]
    public IActionResult Locations()
    {
        Response.Headers.CacheControl = "public,max-age=86400";
        return Ok(Bangladesh.Divisions);
    }

    [HttpGet("meta/numbers")]
    public IActionResult Numbers()
    {
        Response.Headers.CacheControl = "public,max-age=86400";
        return Ok(Bangladesh.Numbers);
    }

    [HttpGet("meta/stats")]
    public async Task<PublicStats> Stats(CancellationToken ct)
    {
        Response.Headers.CacheControl = "public,max-age=30";
        var now = DateTime.UtcNow;
        var since = now.AddDays(-30);
        var rows = await db.Incidents.AsNoTracking().Where(i => i.CreatedAtUtc >= since)
            .Select(i => new { i.Status, i.CreatedAtUtc, i.DispatchedAtUtc, i.District }).ToListAsync(ct);
        var helped = rows.Count(r => r.Status is IncidentStatus.Resolved or IncidentStatus.Closed);
        var times = rows.Where(r => r.DispatchedAtUtc != null).Select(r => (r.DispatchedAtUtc!.Value - r.CreatedAtUtc).TotalMinutes).ToList();
        var responders = await db.ResponderProfiles.CountAsync(r => r.User.IsActive && r.Availability != ResponderAvailability.OffDuty, ct);
        var rating = await db.Feedback.Where(f => f.CreatedAtUtc >= since).Select(f => (double?)f.Rating).AverageAsync(ct);
        return new PublicStats(rows.Count, helped, times.Count > 0 ? Math.Round(times.Average(), 1) : null, responders,
            rows.Select(r => r.District).Where(d => d != null).Distinct().Count(), rating is null ? null : Math.Round(rating.Value, 1), now);
    }

    [HttpGet("meta/recent")]
    public async Task<List<RecentItem>> Recent(CancellationToken ct)
    {
        Response.Headers.CacheControl = "public,max-age=15";
        return await db.Incidents.AsNoTracking().OrderByDescending(i => i.CreatedAtUtc).Take(8)
            .Select(i => new RecentItem(i.Category.ToString(), i.Division, i.District, i.Status.ToString(), i.CreatedAtUtc)).ToListAsync(ct);
    }
}

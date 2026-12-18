using System.Globalization;
using System.Text.Encodings.Web;
using EmergencySupport.Core;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EmergencySupport.Web.Infrastructure;

public static class Ui
{
    public static string Label(this IncidentCategory c) => c switch
    {
        IncidentCategory.Medical => "Medical",
        IncidentCategory.Fire => "Fire",
        IncidentCategory.Police => "Police / crime",
        IncidentCategory.Accident => "Accident",
        IncidentCategory.Disaster => "Disaster / rescue",
        _ => "Other"
    };

    public static string Label(this IncidentPriority p) => p.ToString();

    public static string Label(this IncidentStatus s) => s switch
    {
        IncidentStatus.Submitted => "Received",
        IncidentStatus.Triaged => "Reviewed",
        IncidentStatus.Dispatched => "Responder assigned",
        IncidentStatus.EnRoute => "On the way",
        IncidentStatus.OnScene => "On scene",
        IncidentStatus.Resolved => "Resolved",
        IncidentStatus.Closed => "Closed",
        IncidentStatus.Rejected => "Not actioned",
        _ => "Cancelled"
    };

    public static string Label(this AssignmentStatus s) => s switch
    {
        AssignmentStatus.Offered => "Offered",
        AssignmentStatus.Accepted => "Accepted",
        AssignmentStatus.EnRoute => "On the way",
        AssignmentStatus.OnScene => "On scene",
        AssignmentStatus.Completed => "Completed",
        AssignmentStatus.Declined => "Declined",
        _ => "Cancelled"
    };

    public static string Label(this ResponderUnit u) => u.ToString();
    public static string Label(this ResponderAvailability a) => a == ResponderAvailability.OffDuty ? "Off duty" : a.ToString();

    public static string IconId(this IncidentCategory c) => c switch
    {
        IncidentCategory.Medical => "i-cross",
        IncidentCategory.Fire => "i-flame",
        IncidentCategory.Police => "i-shield",
        IncidentCategory.Accident => "i-car",
        IncidentCategory.Disaster => "i-waves",
        _ => "i-info"
    };

    public static string PriorityIcon(this IncidentPriority p) => p switch
    {
        IncidentPriority.Critical => "i-octagon",
        IncidentPriority.High => "i-triangle",
        IncidentPriority.Medium => "i-dash-circle",
        _ => "i-circle"
    };

    public static string EventLabel(this IncidentEventType t) => t switch
    {
        IncidentEventType.Submitted => "Report received",
        IncidentEventType.Triaged => "Reviewed by operator",
        IncidentEventType.PriorityChanged => "Updated by operator",
        IncidentEventType.Offered => "Responder contacted",
        IncidentEventType.OfferCancelled => "Offer withdrawn",
        IncidentEventType.Accepted => "Responder accepted",
        IncidentEventType.Declined => "Responder declined",
        IncidentEventType.EnRoute => "Responder on the way",
        IncidentEventType.OnScene => "Responder on scene",
        IncidentEventType.Resolved => "Resolved",
        IncidentEventType.Closed => "Closed",
        IncidentEventType.Rejected => "Not actioned",
        IncidentEventType.Cancelled => "Cancelled",
        IncidentEventType.Unassigned => "Responder removed",
        _ => "Note"
    };

    public static (string Controller, string Action) HomeFor(string? role) => role switch
    {
        Roles.Admin => ("Admin", "Index"),
        Roles.Operator => ("Operator", "Queue"),
        Roles.Responder => ("Responder", "Index"),
        _ => ("Incidents", "Index")
    };

    public static IHtmlContent Icon(this IHtmlHelper _, string id, string? css = null) =>
        new HtmlString($"<svg class=\"icon {css}\" aria-hidden=\"true\" focusable=\"false\"><use href=\"#{id}\"/></svg>");

    public static IHtmlContent Priority(this IHtmlHelper h, IncidentPriority p) =>
        new HtmlString($"<span class=\"prio prio--{p.ToString().ToLowerInvariant()}\"><svg class=\"icon\" aria-hidden=\"true\"><use href=\"#{p.PriorityIcon()}\"/></svg>{p.Label()}</span>");

    public static IHtmlContent Status(this IHtmlHelper h, IncidentStatus s)
    {
        var tone = s switch
        {
            IncidentStatus.Dispatched or IncidentStatus.EnRoute or IncidentStatus.OnScene => "active",
            IncidentStatus.Resolved => "done",
            IncidentStatus.Closed or IncidentStatus.Rejected or IncidentStatus.Cancelled => "muted",
            _ => "new"
        };
        return new HtmlString($"<span class=\"chip chip--{tone}\"><span class=\"chip__dot\" aria-hidden=\"true\"></span>{HtmlEncoder.Default.Encode(s.Label())}</span>");
    }

    public static IHtmlContent Category(this IHtmlHelper h, IncidentCategory c) =>
        new HtmlString($"<span class=\"cat\"><svg class=\"icon\" aria-hidden=\"true\"><use href=\"#{c.IconId()}\"/></svg>{HtmlEncoder.Default.Encode(c.Label())}</span>");

    public static IHtmlContent Time(this IHtmlHelper h, DateTime? utc, string mode = "rel")
    {
        if (utc is null) return new HtmlString("â€”");
        var u = DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc);
        var iso = u.ToString("yyyy-MM-ddTHH:mm:ss'Z'", CultureInfo.InvariantCulture);
        var fallback = u.ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture) + " UTC";
        return new HtmlString($"<time datetime=\"{iso}\" data-time=\"{mode}\">{fallback}</time>");
    }

    public static EmergencySupport.Web.Models.PagerVm Pager<T>(EmergencySupport.Web.Services.Page<T> page, Func<int, string> href) =>
        new(page.Number, page.TotalPages, page.Total, href);

    public static string Duration(TimeSpan? t)
    {
        if (t is null) return "â€”";
        var v = t.Value;
        if (v.TotalMinutes < 1) return "< 1 min";
        if (v.TotalHours < 1) return $"{(int)Math.Round(v.TotalMinutes)} min";
        if (v.TotalDays < 1) return $"{(int)v.TotalHours} h {v.Minutes} min";
        return $"{(int)v.TotalDays} d {v.Hours} h";
    }

    public static string Initials(string? name)
    {
        var parts = (name ?? "?").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch { 0 => "?", 1 => parts[0][..1].ToUpperInvariant(), _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant() };
    }

    public static string FirstName(string? name) => (name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";

    public static string Coords(double? lat, double? lon) =>
        lat.HasValue && lon.HasValue ? $"{lat.Value.ToString("0.0000", CultureInfo.InvariantCulture)}, {lon.Value.ToString("0.0000", CultureInfo.InvariantCulture)}" : "";

    public static string MapUrl(double lat, double lon) =>
        $"https://www.openstreetmap.org/?mlat={lat.ToString(CultureInfo.InvariantCulture)}&mlon={lon.ToString(CultureInfo.InvariantCulture)}#map=17/{lat.ToString(CultureInfo.InvariantCulture)}/{lon.ToString(CultureInfo.InvariantCulture)}";
}

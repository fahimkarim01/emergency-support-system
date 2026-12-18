using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using EmergencySupport.Web.Models;
using EmergencySupport.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Web.Controllers;

[Authorize(Roles = Roles.Citizen)]
public class IncidentsController(IncidentService incidents, UserManager<AppUser> users) : AppController
{
    public async Task<IActionResult> Index(string? view, string? q, int page = 1, CancellationToken ct = default)
    {
        var list = await incidents.ListForReporterAsync(Me.Id, view, q, page, ct);

        var active = page == 1 && string.IsNullOrWhiteSpace(q) && (view is null or "all" or "open")
            ? list.Items.FirstOrDefault(i => IncidentStateMachine.IsOpen(i.Status)) : null;
        return View(new MyRequestsVm { Page = list, View = view ?? "all", Q = q, Active = active });
    }

    [HttpGet]
    public async Task<IActionResult> Report()
    {
        var user = await users.GetUserAsync(User);
        return View(new ReportInput { ContactPhone = user?.PhoneNumber ?? "" });
    }

    [HttpPost, EnableRateLimiting("report")]
    public async Task<IActionResult> Report(ReportInput input, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(input);
        var result = await incidents.CreateAsync(Me, input, ct);
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.Error!);
            return View(input);
        }
        TempData["Created"] = result.Value!.ReferenceCode;
        return RedirectToAction(nameof(Details), new { id = result.Value.Id });
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var result = await incidents.GetAsync(Me, id, ct);
        if (!result.Ok) return NotFound();
        var incident = result.Value!;
        return View(new IncidentDetailsVm
        {
            Incident = incident,
            ActiveAssignment = incident.Assignments.FirstOrDefault(a => a.Status is AssignmentStatus.Accepted or AssignmentStatus.EnRoute or AssignmentStatus.OnScene),
            CanCancel = IncidentStateMachine.ReporterCanCancel(incident.Status),
            CanFeedback = incident.Status is IncidentStatus.Resolved or IncidentStatus.Closed && incident.Feedback is null
        });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? reason, CancellationToken ct) =>
        Flash(await incidents.CancelAsync(Me, id, reason, ct), "Your request was cancelled.", RedirectToAction(nameof(Details), new { id }));

    [HttpPost]
    public async Task<IActionResult> Feedback(int id, int rating, string? comment, CancellationToken ct) =>
        Flash(await incidents.LeaveFeedbackAsync(Me, id, rating, comment, ct), "Thank you for your feedback.", RedirectToAction(nameof(Details), new { id }));
}

[Authorize(Policy = "Operations")]
public class OperatorController(DispatchService dispatch, IncidentService incidents) : AppController
{
    public async Task<IActionResult> Queue(string? q, string? view, IncidentPriority? priority, IncidentCategory? category, int page = 1, CancellationToken ct = default)
    {
        var filter = new QueueFilter(q, view ?? "attention", priority, category, page);
        return View(new QueueVm { Filter = filter, Page = await dispatch.QueueAsync(filter, ct), Summary = await dispatch.SummaryAsync(ct) });
    }

    public async Task<IActionResult> QueueRows(string? q, string? view, IncidentPriority? priority, IncidentCategory? category, int page = 1, CancellationToken ct = default)
    {
        var filter = new QueueFilter(q, view ?? "attention", priority, category, page);
        var result = await dispatch.QueueAsync(filter, ct);
        Response.Headers["X-Queue-Total"] = result.Total.ToString();
        return PartialView("_QueueRows", result);
    }

    public async Task<IActionResult> Incident(int id, CancellationToken ct)
    {
        var result = await incidents.GetAsync(Me, id, ct);
        if (!result.Ok) return NotFound();
        var incident = result.Value!;
        var open = incident.Status == IncidentStatus.Triaged && !incident.Assignments.Any(a => a.IsActive);
        return View(new OperatorIncidentVm
        {
            Incident = incident,
            Options = open ? await dispatch.AvailableRespondersAsync(incident, ct) : [],
            ActiveAssignment = incident.Assignments.FirstOrDefault(a => a.IsActive),
            CanTriage = incident.Status is IncidentStatus.Submitted or IncidentStatus.Triaged,
            CanOffer = open
        });
    }

    public async Task<IActionResult> Responders(CancellationToken ct) => View(await dispatch.RespondersOverviewAsync(ct));

    private IActionResult Back(int id) => RedirectToAction(nameof(Incident), new { id });

    [HttpPost]
    public async Task<IActionResult> Triage(int id, IncidentCategory category, IncidentPriority priority, string? note, CancellationToken ct) =>
        Flash(await dispatch.TriageAsync(Me, id, category, priority, note, ct), "Incident reviewed.", Back(id));

    [HttpPost]
    public async Task<IActionResult> Offer(int id, int responderId, CancellationToken ct) =>
        Flash(await dispatch.OfferAsync(Me, id, responderId, ct), "Responder contacted. Waiting for their answer.", Back(id));

    [HttpPost]
    public async Task<IActionResult> Unassign(int id, string? reason, CancellationToken ct) =>
        Flash(await dispatch.UnassignAsync(Me, id, reason, ct), "Responder removed. The incident is back in the queue.", Back(id));

    [HttpPost]
    public async Task<IActionResult> Reject(int id, string? reason, CancellationToken ct) =>
        Flash(await dispatch.RejectAsync(Me, id, reason, ct), "Incident closed as not actioned.", Back(id));

    [HttpPost]
    public async Task<IActionResult> Close(int id, CancellationToken ct) =>
        Flash(await dispatch.CloseAsync(Me, id, ct), "Incident closed.", Back(id));

    [HttpPost]
    public async Task<IActionResult> Note(int id, string? note, CancellationToken ct) =>
        Flash(await dispatch.AddNoteAsync(Me, id, note, ct), "Note added to the timeline.", Back(id));
}

[Authorize(Roles = Roles.Responder)]
public class ResponderController(ResponderService responders, IncidentService incidents) : AppController
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var dashboard = await responders.DashboardAsync(Me.Id, ct);
        return dashboard is null ? View("NoProfile") : View(dashboard);
    }

    public async Task<IActionResult> History(int page = 1, CancellationToken ct = default) =>
        View(await responders.HistoryAsync(Me.Id, page, ct));

    public async Task<IActionResult> Incident(int id, CancellationToken ct)
    {
        var result = await incidents.GetAsync(Me, id, ct);
        if (!result.Ok) return NotFound();
        var mine = result.Value!.Assignments.Where(a => a.Responder.UserId == Me.Id).OrderByDescending(a => a.OfferedAtUtc).First();
        return View(new ResponderIncidentVm { Incident = result.Value, Assignment = mine });
    }

    [HttpPost]
    public async Task<IActionResult> Respond(int assignmentId, bool accept, string? reason, CancellationToken ct)
    {
        var r = await responders.RespondAsync(Me, assignmentId, accept, reason, ct);
        return Flash(r, accept ? "Assignment accepted. Head to the location." : "Offer declined. The operator has been told.", RedirectToAction(nameof(Index)));
    }

    [HttpPost]
    public async Task<IActionResult> Advance(int assignmentId, string? note, CancellationToken ct) =>
        Flash(await responders.AdvanceAsync(Me, assignmentId, note, ct), "Status updated.", RedirectToAction(nameof(Index)));

    [HttpPost]
    public async Task<IActionResult> Availability(ResponderAvailability value, CancellationToken ct) =>
        Flash(await responders.SetAvailabilityAsync(Me, value, ct), value == ResponderAvailability.Available ? "You are available for dispatch." : "You are off duty.", RedirectToAction(nameof(Index)));

    [HttpPost]
    public async Task<IActionResult> Location(double lat, double lon, CancellationToken ct)
    {
        var r = await responders.UpdateLocationAsync(Me, lat, lon, ct);
        return r.Ok ? NoContent() : BadRequest(new { error = r.Error });
    }
}

[Authorize]
public class NotificationsController(NotificationService notifications, AppDbContext db) : AppController
{
    public async Task<IActionResult> Index(bool unread = false, int page = 1, CancellationToken ct = default) =>
        View(new NotificationsVm { Page = await notifications.PageAsync(Me.Id, unread, page, 20, ct), UnreadOnly = unread });

    [HttpPost]
    public async Task<IActionResult> Open(int id, CancellationToken ct)
    {
        var incidentId = await db.Notifications.Where(n => n.Id == id && n.UserId == Me.Id).Select(n => n.IncidentId).FirstOrDefaultAsync(ct);
        await notifications.MarkReadAsync(Me.Id, id, ct);
        if (incidentId is null) return RedirectToAction(nameof(Index));
        return Me.Role switch
        {
            Roles.Admin or Roles.Operator => RedirectToAction("Incident", "Operator", new { id = incidentId }),
            Roles.Responder => RedirectToAction("Incident", "Responder", new { id = incidentId }),
            _ => RedirectToAction("Details", "Incidents", new { id = incidentId })
        };
    }

    [HttpPost]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(Me.Id, ct);
        return RedirectToAction(nameof(Index));
    }
}

[Authorize(Roles = Roles.Admin)]
public class AdminController(
    AnalyticsService analytics, UserAdminService userAdmin, DemoService demo, AppDbContext db) : AppController
{
    public async Task<IActionResult> Index(int days = 30, CancellationToken ct = default) => View(await analytics.SummaryAsync(days, ct));

    public async Task<IActionResult> Users(string? q, string? role, int page = 1, CancellationToken ct = default) =>
        View(new UsersVm { Page = await userAdmin.ListAsync(q, role, page, ct), Q = q, Role = role });

    [HttpGet]
    public IActionResult CreateStaff() => View(new CreateStaffVm());

    [HttpPost]
    public async Task<IActionResult> CreateStaff(CreateStaffVm vm, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(vm);
        var result = await userAdmin.CreateStaffAsync(Me, vm.Email, vm.FullName, vm.Role, vm.Unit, ct);
        if (!result.Ok) { ModelState.AddModelError("", result.Error!); return View(vm); }
        vm.Created = result.Value;
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> SetActive(int id, bool active, string? returnTo, CancellationToken ct) =>
        Flash(await GuardDemo(id) ?? await userAdmin.SetActiveAsync(Me, id, active, ct), active ? "Account activated." : "Account deactivated.", RedirectToAction(nameof(Users)));

    [HttpPost]
    public async Task<IActionResult> ChangeRole(int id, string role, ResponderUnit? unit, CancellationToken ct) =>
        Flash(await GuardDemo(id) ?? await userAdmin.ChangeRoleAsync(Me, id, role, unit, ct), "Role updated.", RedirectToAction(nameof(Users)));

    [HttpPost]
    public async Task<IActionResult> ResetPassword(int id)
    {
        var guard = await GuardDemo(id);
        if (guard is not null) { TempData["Error"] = guard.Error; return RedirectToAction(nameof(Users)); }
        var result = await userAdmin.ResetPasswordAsync(Me, id);
        if (!result.Ok) { TempData["Error"] = result.Error; return RedirectToAction(nameof(Users)); }
        return View("PasswordReset", result.Value);
    }

    public async Task<IActionResult> Audit(int page = 1, CancellationToken ct = default) => View(await userAdmin.AuditAsync(page, ct));

    [HttpPost]
    public async Task<IActionResult> ResetDemo()
    {
        if (!demo.Enabled) return NotFound();
        await demo.ResetAsync(Me);
        TempData["Success"] = "Demo data was reset to the sample incidents.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<Result?> GuardDemo(int userId)
    {
        if (!demo.Enabled) return null;
        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync();
        return email is not null && email.EndsWith("@demo.example", StringComparison.OrdinalIgnoreCase)
            ? Result.Failure(Fail.Forbidden, "Demo accounts are shared and protected, so they can't be changed here.") : null;
    }
}

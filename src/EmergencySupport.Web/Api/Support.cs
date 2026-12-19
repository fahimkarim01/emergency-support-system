using EmergencySupport.Data.Seed;
using EmergencySupport.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmergencySupport.Web.Api;

public static class ErrorCodes
{
    private static readonly Dictionary<string, string> Known = new()
    {
        ["A responder has already been offered or assigned."] = "already_offered",
        ["An account with that email already exists."] = "email_taken",
        ["Finish your current assignment before changing availability."] = "finish_assignment_first",
        ["Someone else just updated this incident. Reload the page and try again."] = "stale",
        ["Thank you, feedback was already recorded for this request."] = "feedback_done",
        ["That responder or incident already has an active assignment."] = "already_assigned",
        ["This incident is no longer waiting for a responder."] = "not_waiting",
        ["This offer is no longer open."] = "offer_closed",
        ["This responder has an active assignment. Re-assign it first."] = "responder_busy_job",
        ["Only citizen accounts can report an emergency."] = "citizens_only",
        ["Only operators can do that."] = "operators_only",
        ["A responder is already on this. Please call the operator to change it."] = "cannot_cancel",
        ["Add a short reason (for example: duplicate, false alarm)."] = "reason_required",
        ["Busy is set automatically when you accept an assignment."] = "busy_automatic",
        ["Choose a rating from 1 to 5."] = "rating_range",
        ["Choose what is happening."] = "choose_type",
        ["Name and email are required."] = "name_email_required",
        ["Nothing to update on this assignment."] = "nothing_to_update",
        ["Only incidents that have not been dispatched can be rejected."] = "cannot_reject",
        ["Only resolved incidents can be closed."] = "cannot_close",
        ["Set yourself to Available before accepting."] = "set_available",
        ["Share your location or type an address so help can find you."] = "location_required",
        ["Staff accounts can be Operator, Responder or Admin."] = "staff_roles",
        ["That location is not valid."] = "location_invalid",
        ["There is no responder to remove (they may already be on scene)."] = "no_responder_to_remove",
        ["This incident can no longer be re-triaged."] = "cannot_retriage",
        ["Unknown role."] = "unknown_role",
        ["Write a note first."] = "note_required",
        ["You can leave feedback once the request is resolved."] = "feedback_early",
        ["You cannot change your own role."] = "own_role",
        ["You cannot deactivate your own account."] = "own_account",
        ["Assignment not found."] = "not_found",
        ["Incident not found."] = "not_found",
        ["Responder not found."] = "not_found",
        ["Responder profile not found."] = "not_found",
        ["User not found."] = "not_found",
        ["We could not find that request."] = "not_found"
    };

    public static string For(Result r)
    {
        if (r.Error is not null && Known.TryGetValue(r.Error, out var code)) return code;
        if (r.Error is not null && r.Error.EndsWith("is not available right now.")) return "responder_unavailable";
        return r.Code switch { Fail.NotFound => "not_found", Fail.Forbidden => "forbidden", Fail.Conflict => "conflict", _ => "invalid" };
    }
}

public class DemoScope(IHttpContextAccessor http)
{
    public const string Claim = "ess:demo";
    public bool Active => http.HttpContext?.User.HasClaim(Claim, "1") == true;
}

[ApiController]
public abstract class ApiBase : ControllerBase
{
    protected Actor Me => Actor.From(User);

    protected IActionResult Problem(Result r)
    {
        var status = r.Code switch
        {
            Fail.NotFound => 404, Fail.Forbidden => 403, Fail.Conflict => 409, _ => 400
        };
        var p = new ProblemDetails { Status = status, Title = r.Error, Detail = r.Error };
        p.Extensions["code"] = ErrorCodes.For(r);
        return new ObjectResult(p) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }

    protected IActionResult Problem(int status, string code, string message)
    {
        var p = new ProblemDetails { Status = status, Title = message, Detail = message };
        p.Extensions["code"] = code;
        return new ObjectResult(p) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }

    protected IActionResult Done(Result r) => r.Ok ? NoContent() : Problem(r);
}

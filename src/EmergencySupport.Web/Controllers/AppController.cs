using EmergencySupport.Web.Infrastructure;
using EmergencySupport.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmergencySupport.Web.Controllers;

public abstract class AppController : Controller
{
    protected Actor Me => Actor.From(User);

    protected IActionResult RedirectToRoleHome()
    {
        var (controller, action) = Ui.HomeFor(User.IsInRole(Core.Roles.Admin) ? Core.Roles.Admin
            : User.IsInRole(Core.Roles.Operator) ? Core.Roles.Operator
            : User.IsInRole(Core.Roles.Responder) ? Core.Roles.Responder : Core.Roles.Citizen);
        return RedirectToAction(action, controller);
    }

    protected IActionResult Flash(Result result, string success, IActionResult next)
    {
        if (result.Ok) TempData["Success"] = success;
        else TempData["Error"] = result.Error;
        return next;
    }

    protected IActionResult? NotFoundIf(Result result) => result.Code == Fail.NotFound ? NotFound() : null;
}

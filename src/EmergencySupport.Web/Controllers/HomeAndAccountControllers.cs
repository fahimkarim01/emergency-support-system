using System.Diagnostics;
using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data.Seed;
using EmergencySupport.Web.Models;
using EmergencySupport.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EmergencySupport.Web.Controllers;

[AllowAnonymous]
public class HomeController(IConfiguration config, DemoService demo) : AppController
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoleHome();
        return View(new LandingVm { Demo = demo.Enabled, EmergencyNumber = config["App:EmergencyNumber"] ?? "999" });
    }

    public IActionResult About() => View(new LandingVm { Demo = demo.Enabled, EmergencyNumber = config["App:EmergencyNumber"] ?? "999" });

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(Activity.Current?.Id ?? HttpContext.TraceIdentifier);

    [Route("Home/Status/{code:int}")]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;
        return View("Status", code);
    }
}

public class AccountController(
    SignInManager<AppUser> signIn, UserManager<AppUser> users, DemoService demo) : AppController
{
    private static readonly Dictionary<string, string> DemoAccounts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["citizen"] = DemoData.CitizenEmail,
        ["responder"] = DemoData.ResponderEmail,
        ["operator"] = DemoData.OperatorEmail,
        ["admin"] = DemoData.AdminEmail
    };

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToRoleHome();
        return View(new LoginVm { ReturnUrl = returnUrl });
    }

    [AllowAnonymous, HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var user = await users.FindByEmailAsync(vm.Email.Trim());
        var result = user is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await signIn.PasswordSignInAsync(user, vm.Password, vm.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
            return !string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl) ? LocalRedirect(vm.ReturnUrl) : RedirectToRoleHome();

        ModelState.AddModelError("", result.IsLockedOut
            ? "Too many attempts. This account is locked for 10 minutes."
            : result.IsNotAllowed
                ? "This account is not active. Please contact an administrator."
                : "The email or password is incorrect.");
        vm.Password = "";
        return View(vm);
    }

    [AllowAnonymous, HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> DemoLogin(string role)
    {
        if (!demo.Enabled || !DemoAccounts.TryGetValue(role ?? "", out var email)) return NotFound();
        var user = await users.FindByEmailAsync(email);
        if (user is null || !await signIn.CanSignInAsync(user)) return NotFound();
        await signIn.SignInAsync(user, isPersistent: false);
        return RedirectToRoleHome();
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Register() => User.Identity?.IsAuthenticated == true ? RedirectToRoleHome() : View(new RegisterVm());

    [AllowAnonymous, HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = new AppUser
        {
            UserName = vm.Email.Trim(), Email = vm.Email.Trim(), FullName = vm.FullName.Trim(),
            PhoneNumber = vm.Phone.Trim(), IsActive = true, CreatedAtUtc = DateTime.UtcNow
        };
        var created = await users.CreateAsync(user, vm.Password);
        if (!created.Succeeded)
        {
            foreach (var e in created.Errors)
                ModelState.AddModelError(e.Code.Contains("Email") || e.Code.Contains("UserName") ? nameof(vm.Email) : nameof(vm.Password),
                    e.Code.Contains("Duplicate") ? "An account with this email already exists." : e.Description);
            return View(vm);
        }
        await users.AddToRoleAsync(user, Roles.Citizen);
        await signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = "Welcome. Your account is ready.";
        return RedirectToRoleHome();
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    [Authorize, HttpGet]
    public async Task<IActionResult> Profile() => View(await BuildProfileAsync());

    [Authorize, HttpPost]
    public async Task<IActionResult> Profile(ProfileVm vm)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (!ModelState.IsValid)
        {
            var current = await BuildProfileAsync();
            vm.Email = current.Email; vm.Role = current.Role; vm.IsDemoAccount = current.IsDemoAccount;
            return View(vm);
        }
        user.FullName = vm.FullName.Trim();
        user.PhoneNumber = vm.Phone.Trim();
        user.Address = string.IsNullOrWhiteSpace(vm.Address) ? null : vm.Address.Trim();
        await users.UpdateAsync(user);
        await signIn.RefreshSignInAsync(user);
        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordVm vm)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (IsDemoAccount(user)) { TempData["Error"] = "Demo accounts are shared, so their password can't be changed."; return RedirectToAction(nameof(Profile)); }
        if (!ModelState.IsValid) { TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)); return RedirectToAction(nameof(Profile)); }

        var result = await users.ChangePasswordAsync(user, vm.Current, vm.New);
        if (!result.Succeeded) { TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description)); return RedirectToAction(nameof(Profile)); }
        await signIn.RefreshSignInAsync(user);
        TempData["Success"] = "Password changed.";
        return RedirectToAction(nameof(Profile));
    }

    private bool IsDemoAccount(AppUser u) => demo.Enabled && (u.Email?.EndsWith("@demo.example", StringComparison.OrdinalIgnoreCase) ?? false);

    private async Task<ProfileVm> BuildProfileAsync()
    {
        var user = (await users.GetUserAsync(User))!;
        return new ProfileVm
        {
            FullName = user.FullName, Phone = user.PhoneNumber ?? "", Address = user.Address, Email = user.Email ?? "",
            Role = User.IsInRole(Roles.Admin) ? "Administrator" : User.IsInRole(Roles.Operator) ? "Operator" : User.IsInRole(Roles.Responder) ? "Responder" : "Citizen",
            IsDemoAccount = IsDemoAccount(user)
        };
    }
}

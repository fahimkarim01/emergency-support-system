using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data.Seed;
using EmergencySupport.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EmergencySupport.Web.Api;

public sealed record SessionUser(int Id, string Name, string Email, string Role, string? Phone, string? Address, bool Demo, DateTime? ExpiresAtUtc);
public sealed record SessionInfo(SessionUser? User, string Csrf, bool DemoEnabled, string Today);
public sealed record LoginBody([Required, EmailAddress, StringLength(256)] string Email, [Required, StringLength(100)] string Password, bool Remember);
public sealed record RegisterBody(
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, RegularExpression(@"^(?:\+?880|0)1[3-9]\d{8}$")] string Phone,
    [Required, StringLength(100, MinimumLength = 8)] string Password);
public sealed record ProfileBody([Required, StringLength(100, MinimumLength = 2)] string FullName, [Required, RegularExpression(@"^(?:\+?880|0)1[3-9]\d{8}$")] string Phone, [StringLength(300)] string? Address);
public sealed record PasswordBody([Required] string Current, [Required, StringLength(100, MinimumLength = 8)] string New);
public sealed record DemoBody([Required] string Role);

[Route("api/v1")]
public class AuthApi(SignInManager<AppUser> signIn, UserManager<AppUser> users, IAntiforgery antiforgery, DemoService demo, DemoActivity activity) : ApiBase
{
    private static readonly AppUser Placeholder = new() { UserName = "placeholder" };
    public static readonly TimeSpan DemoLifetime = TimeSpan.FromMinutes(30);

    [HttpGet("session"), AllowAnonymous]
    public async Task<SessionInfo> Session()
    {
        var token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken ?? "";
        SessionUser? user = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            var u = await users.GetUserAsync(User);
            if (u is not null)
            {
                var ticket = await HttpContext.AuthenticateAsync();
                var isDemo = User.HasClaim(DemoScope.Claim, "1");
                user = new SessionUser(u.Id, u.FullName, u.Email ?? "", Me.Role, u.PhoneNumber, u.Address, isDemo,
                    isDemo ? ticket.Properties?.ExpiresUtc?.UtcDateTime : null);
            }
        }
        Response.Headers.CacheControl = "no-store";
        return new SessionInfo(user, token, demo.Enabled, DateTime.UtcNow.ToString("O"));
    }

    [HttpPost("auth/login"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginBody body)
    {
        var user = await users.FindByEmailAsync(body.Email.Trim());
        if (user is null) users.PasswordHasher.HashPassword(Placeholder, body.Password);
        var result = user is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await signIn.PasswordSignInAsync(user, body.Password, body.Remember, lockoutOnFailure: true);
        if (result.Succeeded) return NoContent();
        if (result.IsLockedOut) return Problem(423, "locked", "Too many attempts.");
        if (result.IsNotAllowed) return Problem(403, "inactive", "This account is not active.");
        return Problem(401, "bad_credentials", "The email or password is incorrect.");
    }

    [HttpPost("auth/register"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterBody body)
    {
        var email = body.Email.Trim();
        var user = new AppUser
        {
            UserName = email, Email = email, FullName = body.FullName.Trim(), PhoneNumber = Phones.Normalize(body.Phone),
            IsActive = true, CreatedAtUtc = DateTime.UtcNow
        };
        var created = await users.CreateAsync(user, body.Password);
        if (!created.Succeeded)
        {
            if (created.Errors.Any(e => e.Code.Contains("Duplicate"))) return Problem(409, "email_taken", "An account with this email already exists.");
            return Problem(400, "weak_password", "Password needs at least 8 characters and a number.");
        }
        await users.AddToRoleAsync(user, Roles.Citizen);
        await signIn.SignInAsync(user, isPersistent: false);
        return NoContent();
    }

    [HttpPost("auth/logout"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    [HttpPost("demo/start"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> StartDemo(DemoBody body)
    {
        if (!demo.Enabled) return Problem(404, "not_found", "Demo is not available.");
        var email = body.Role.ToLowerInvariant() switch
        {
            "citizen" => SampleAccounts.CitizenEmail,
            "operator" => SampleAccounts.OperatorEmail,
            "responder" => SampleAccounts.ResponderEmail,
            _ => null
        };
        if (email is null) return Problem(400, "unknown_role", "Unknown role.");
        var user = await users.FindByEmailAsync(email);
        if (user is null) return Problem(503, "demo_unavailable", "Demo is starting up. Try again in a moment.");
        var expires = DateTimeOffset.UtcNow.Add(DemoLifetime);
        var props = new AuthenticationProperties { IsPersistent = false, AllowRefresh = false, ExpiresUtc = expires, IssuedUtc = DateTimeOffset.UtcNow };
        activity.Touch();
        await signIn.SignOutAsync();
        await signIn.SignInWithClaimsAsync(user, props, [new Claim(DemoScope.Claim, "1")]);
        return NoContent();
    }

    [HttpPut("profile"), Authorize]
    public async Task<IActionResult> UpdateProfile(ProfileBody body)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (User.HasClaim(DemoScope.Claim, "1")) return Problem(403, "demo_readonly", "Demo accounts are shared and cannot be edited.");
        user.FullName = body.FullName.Trim();
        user.PhoneNumber = Phones.Normalize(body.Phone);
        user.Address = string.IsNullOrWhiteSpace(body.Address) ? null : body.Address.Trim();
        await users.UpdateAsync(user);
        await signIn.RefreshSignInAsync(user);
        return NoContent();
    }

    [HttpPost("profile/password"), Authorize, EnableRateLimiting("auth")]
    public async Task<IActionResult> ChangePassword(PasswordBody body)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (User.HasClaim(DemoScope.Claim, "1")) return Problem(403, "demo_readonly", "Demo accounts are shared and cannot be edited.");
        var r = await users.ChangePasswordAsync(user, body.Current, body.New);
        if (!r.Succeeded) return Problem(400, r.Errors.Any(e => e.Code == "PasswordMismatch") ? "bad_credentials" : "weak_password", "Could not change the password.");
        await signIn.RefreshSignInAsync(user);
        return NoContent();
    }
}

public static class Phones
{
    public static string Normalize(string input)
    {
        var d = new string(input.Where(char.IsDigit).ToArray());
        if (d.StartsWith("880")) d = d[3..];
        if (d.StartsWith('0')) d = d[1..];
        return "+880" + d;
    }
}

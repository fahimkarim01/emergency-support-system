using System.Threading.RateLimiting;
using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using EmergencySupport.Data.Seed;
using EmergencySupport.Web.Infrastructure;
using EmergencySupport.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

var provider = config["Database:Provider"] ?? "SqlServer";
var connection = config.GetConnectionString("Default")
                 ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase)) o.UseSqlite(connection);
    else o.UseSqlServer(connection, sql => sql.EnableRetryOnFailure(3));
});

builder.Services
    .AddIdentity<AppUser, AppRole>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        o.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager<ActiveUserSignInManager>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "ess.auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";

    o.Events.OnRedirectToLogin = ctx => RedirectOrStatus(ctx, StatusCodes.Status401Unauthorized);
    o.Events.OnRedirectToAccessDenied = ctx => RedirectOrStatus(ctx, StatusCodes.Status403Forbidden);
});
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

static Task RedirectOrStatus(Microsoft.AspNetCore.Authentication.RedirectContext<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions> ctx, int status)
{
    if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = status;
    else ctx.Response.Redirect(ctx.RedirectUri);
    return Task.CompletedTask;
}

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Operations", p => p.RequireRole(Roles.Admin, Roles.Operator));

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddAntiforgery(o => { o.HeaderName = "RequestVerificationToken"; o.Cookie.Name = "ess.csrf"; });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Emergency Support System API",
        Version = "v1",
        Description = "Read-only JSON endpoints used by the web app. Authentication is the same cookie as the website: sign in at /Account/Login first."
    });
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = config.GetValue("RateLimit:AuthPerMinute", 30), Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("report", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.User.Identity?.Name ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 6, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
});

builder.Services.AddScoped<IncidentLifecycle>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<IncidentService>();
builder.Services.AddScoped<DispatchService>();
builder.Services.AddScoped<ResponderService>();
builder.Services.AddScoped<AnalyticsService>();
builder.Services.AddScoped<UserAdminService>();
builder.Services.AddScoped<DemoService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var demo = config.GetValue<bool>("Demo:Enabled");
        await DbInitializer.InitializeAsync(
            scope.ServiceProvider.GetRequiredService<AppDbContext>(),
            scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(),
            scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>(),
            new SeedOptions(config.GetValue("Database:MigrateOnStartup", true), demo,
                config["Demo:Password"] ?? "Demo#2026ess", config["Admin:Email"], config["Admin:Password"]));
    }
    catch (Exception ex)
    {

        log.LogError(ex, "Database initialisation failed.");
    }
}

app.UseWhen(c => c.Request.Path.StartsWithSegments("/api"), api => api.UseExceptionHandler(h => h.Run(async ctx =>
{
    ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
    ctx.Response.ContentType = "application/problem+json";
    await ctx.Response.WriteAsJsonAsync(new ProblemDetails
    {
        Status = 500,
        Title = "Something went wrong",
        Detail = "The server could not complete the request. Try again shortly.",
        Instance = ctx.TraceIdentifier
    });
})));
app.UseWhen(c => !c.Request.Path.StartsWithSegments("/api"), web => web.UseExceptionHandler("/Home/Error"));
if (!app.Environment.IsDevelopment() && config.GetValue<bool>("App:RequireHttps"))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "public,max-age=86400"
});
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI(o => { o.RoutePrefix = "api/docs"; o.SwaggerEndpoint("/swagger/v1/swagger.json", "Emergency Support System API v1"); });

app.MapGet("/health", async (AppDbContext db, DemoService demo, ILogger<Program> log) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync()) return Results.Json(new { status = "unhealthy" }, statusCode: 503);
        await demo.ResetIfStaleAsync(TimeSpan.FromHours(config.GetValue("Demo:ResetHours", 24)));
        return Results.Json(new { status = "healthy", utc = DateTime.UtcNow });
    }
    catch (Exception ex)
    {
        log.LogError(ex, "Health check failed.");
        return Results.Json(new { status = "unhealthy" }, statusCode: 503);
    }
}).AllowAnonymous().DisableAntiforgery();

app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();

public partial class Program;

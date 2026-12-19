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

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddSignalR();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<EmergencySupport.Web.Api.DemoScope>();
builder.Services.AddScoped<EmergencySupport.Web.Api.LiveSignal>();
builder.Services.AddSingleton<EmergencySupport.Web.Api.DemoActivity>();
builder.Services.AddHostedService<EmergencySupport.Web.Api.ActivityService>();
builder.Services.AddAntiforgery(o => { o.HeaderName = "RequestVerificationToken"; o.Cookie.Name = "ess.csrf"; });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Emergency Support System API",
        Version = "v1",
        Description = "JSON endpoints used by the web app. Authentication is the same cookie as the website, so sign in through the site first."
    });
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = config.GetValue("RateLimit:AuthPerMinute", 30), Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("report", ctx => RateLimitPartition.GetFixedWindowLimiter(
        (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown") + "|" + (ctx.User.Identity?.Name ?? ""),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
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
        await DbInitializer.InitializeAsync(
            scope.ServiceProvider.GetRequiredService<AppDbContext>(),
            scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(),
            scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>(),
            new SeedOptions(config.GetValue("Database:MigrateOnStartup", true),
                config["Admin:Email"], config["Admin:Password"]));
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
if (!app.Environment.IsDevelopment() && config.GetValue<bool>("App:RequireHttps"))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl =
        ctx.File.Name == "index.html" ? "no-cache" : ctx.Context.Request.Path.StartsWithSegments("/assets") ? "public,max-age=31536000,immutable" : "public,max-age=86400"
});
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI(o => { o.RoutePrefix = "api/docs"; o.SwaggerEndpoint("/swagger/v1/swagger.json", "Emergency Support System API v1"); });

app.MapGet("/health", async (AppDbContext db, ILogger<Program> log) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync()) return Results.Json(new { status = "unhealthy" }, statusCode: 503);
        return Results.Json(new { status = "healthy", utc = DateTime.UtcNow });
    }
    catch (Exception ex)
    {
        log.LogError(ex, "Health check failed.");
        return Results.Json(new { status = "unhealthy" }, statusCode: 503);
    }
}).AllowAnonymous().DisableAntiforgery();

app.MapControllers();
app.MapHub<EmergencySupport.Web.Api.LiveHub>("/hubs/live");
app.MapFallbackToFile("{*path:regex(^(?!api/|hubs/).*$)}", "index.html");
app.Run();

public partial class Program;

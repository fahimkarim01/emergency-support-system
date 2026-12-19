using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using EmergencySupport.Data.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Web.Api;

public class DemoActivity
{
    private long lastStart;
    public SemaphoreSlim Wake { get; } = new(0, 1);
    public void Touch()
    {
        Interlocked.Exchange(ref lastStart, DateTime.UtcNow.Ticks);
        try { Wake.Release(); } catch (SemaphoreFullException) { }
    }
    public bool Recent => Interlocked.Read(ref lastStart) > 0 && DateTime.UtcNow.Ticks - Interlocked.Read(ref lastStart) < TimeSpan.FromMinutes(35).Ticks;
}

public sealed class ActivityService(IServiceScopeFactory scopes, DemoActivity activity, IConfiguration config, ILogger<ActivityService> log) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(75);
    private DateTime lastCleanup = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (!config.GetValue<bool>("Demo:Enabled") || !config.GetValue("Demo:Background", true)) return;
        try { await Task.Delay(TimeSpan.FromSeconds(20), stop); }
        catch (OperationCanceledException) { return; }
        while (!stop.IsCancellationRequested)
        {
            try { await TickAsync(stop); }
            catch (Exception ex) { log.LogWarning(ex, "Activity tick failed."); }
            try { await activity.Wake.WaitAsync(Interval, stop); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var live = scope.ServiceProvider.GetRequiredService<LiveSignal>();
        var created = await new ActivityGenerator(db, users).TickAsync(DateTime.UtcNow, activity.Recent, ct);
        if (DateTime.UtcNow - lastCleanup > TimeSpan.FromHours(1))
        {
            lastCleanup = DateTime.UtcNow;
            await RemoveStaleVisitorsAsync(db, users, ct);
        }
        if (created > 0 || activity.Recent) await live.ChangedAsync();
    }

    private static async Task RemoveStaleVisitorsAsync(AppDbContext db, UserManager<AppUser> users, CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow.AddHours(-24);
        var citizenRole = await db.Roles.Where(r => r.Name == Roles.Citizen).Select(r => r.Id).FirstAsync(ct);
        var stale = await db.Users.Where(u => !u.IsSample && u.CreatedAtUtc < cutoff && db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == citizenRole)).ToListAsync(ct);
        foreach (var u in stale)
        {
            var ids = db.Incidents.Where(i => i.ReporterId == u.Id).Select(i => i.Id);
            await db.Notifications.Where(n => n.UserId == u.Id || (n.IncidentId != null && ids.Contains(n.IncidentId.Value))).ExecuteDeleteAsync(ct);
            await db.Feedback.Where(f => ids.Contains(f.IncidentId)).ExecuteDeleteAsync(ct);
            await db.Assignments.Where(a => ids.Contains(a.IncidentId)).ExecuteDeleteAsync(ct);
            await db.IncidentEvents.Where(e => ids.Contains(e.IncidentId) || e.ActorId == u.Id).ExecuteDeleteAsync(ct);
            await db.Incidents.Where(i => i.ReporterId == u.Id).ExecuteDeleteAsync(ct);
            await db.AuditLogs.Where(a => a.ActorId == u.Id).ExecuteDeleteAsync(ct);
            await users.DeleteAsync(u);
        }
    }
}

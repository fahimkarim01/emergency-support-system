using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Web.Services;

public sealed record NotificationItem(int Id, string Message, int? IncidentId, bool IsRead, DateTime CreatedAtUtc);

public class NotificationService(AppDbContext db)
{

    public void Add(IEnumerable<int> userIds, string message, int? incidentId)
    {
        foreach (var id in userIds.Distinct())
            db.Notifications.Add(new Notification { UserId = id, Message = message, IncidentId = incidentId, CreatedAtUtc = DateTime.UtcNow });
    }

    public void Add(Incident incident, IEnumerable<int> userIds, string message) => Add(userIds, message, incident.Id == 0 ? null : incident.Id);

    public async Task<List<int>> OperationsUserIdsAsync(CancellationToken ct = default)
    {
        var roleIds = await db.Roles.Where(r => r.Name == Roles.Operator || r.Name == Roles.Admin).Select(r => r.Id).ToListAsync(ct);
        return await db.UserRoles.Where(ur => roleIds.Contains(ur.RoleId))
            .Join(db.Users.Where(u => u.IsActive), ur => ur.UserId, u => u.Id, (ur, u) => u.Id)
            .Distinct().ToListAsync(ct);
    }

    public Task<int> UnreadCountAsync(int userId, CancellationToken ct = default) =>
        db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);

    public async Task<List<NotificationItem>> LatestAsync(int userId, int take, CancellationToken ct = default) =>
        await db.Notifications.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAtUtc).Take(take)
            .Select(n => new NotificationItem(n.Id, n.Message, n.IncidentId, n.IsRead, n.CreatedAtUtc)).ToListAsync(ct);

    public async Task<Page<NotificationItem>> PageAsync(int userId, bool unreadOnly, int page, int size = 20, CancellationToken ct = default)
    {
        var q = db.Notifications.Where(n => n.UserId == userId);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(n => n.CreatedAtUtc).Skip((Math.Max(page, 1) - 1) * size).Take(size)
            .Select(n => new NotificationItem(n.Id, n.Message, n.IncidentId, n.IsRead, n.CreatedAtUtc)).ToListAsync(ct);
        return new Page<NotificationItem>(items, Math.Max(page, 1), size, total);
    }

    public async Task MarkReadAsync(int userId, int notificationId, CancellationToken ct = default) =>
        await db.Notifications.Where(n => n.Id == notificationId && n.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), ct);

    public async Task MarkAllReadAsync(int userId, CancellationToken ct = default) =>
        await db.Notifications.Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), ct);
}

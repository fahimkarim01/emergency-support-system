using System.Security.Cryptography;
using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using EmergencySupport.Data.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Web.Services;

public sealed record ReportSummary(
    int Days, int Total, int Open, int Finished,
    TimeSpan? MedianAcknowledge, TimeSpan? MedianDispatch, TimeSpan? MedianResolve,
    double? AverageRating, int RatingCount,
    IReadOnlyList<(string Label, int Count)> ByCategory,
    IReadOnlyList<(string Label, int Count)> ByPriority,
    IReadOnlyList<(string Label, int Count)> ByStatus,
    IReadOnlyList<(string Label, int Count)> PerDay,
    IReadOnlyList<ResponderStat> Responders);

public sealed record ResponderStat(string Name, ResponderUnit Unit, int Completed, double? AverageRating);

public class AnalyticsService(AppDbContext db)
{
    public async Task<ReportSummary> SummaryAsync(int days, CancellationToken ct = default)
    {
        days = days is 7 or 30 or 90 ? days : 30;
        var since = DateTime.UtcNow.Date.AddDays(-(days - 1));
        var rows = await db.Incidents.AsNoTracking().Where(i => i.CreatedAtUtc >= since)
            .Select(i => new
            {
                i.Category, i.Priority, i.Status, i.CreatedAtUtc, i.AcknowledgedAtUtc, i.DispatchedAtUtc, i.ResolvedAtUtc,
                Rating = i.Feedback != null ? (int?)i.Feedback.Rating : null
            }).ToListAsync(ct);

        static IReadOnlyList<(string, int)> Count<T>(IEnumerable<T> src, Func<T, string> key, IEnumerable<string>? order = null)
        {
            var groups = src.GroupBy(key).ToDictionary(g => g.Key, g => g.Count());
            var keys = order is null ? groups.Keys.OrderByDescending(k => groups[k]) : order.Where(groups.ContainsKey);
            return keys.Select(k => (k, groups[k])).ToList();
        }

        var perDay = Enumerable.Range(0, days).Select(d => since.AddDays(d))
            .Select(d => (d.ToString("MMM d"), rows.Count(r => r.CreatedAtUtc.Date == d))).ToList();

        var ratings = rows.Where(r => r.Rating.HasValue).Select(r => r.Rating!.Value).ToList();
        var assignments = await db.Assignments.AsNoTracking()
            .Where(a => a.Status == AssignmentStatus.Completed && a.Incident.CreatedAtUtc >= since)
            .Select(a => new { a.Responder.User.FullName, a.Responder.Unit, Rating = a.Incident.Feedback != null ? (int?)a.Incident.Feedback.Rating : null })
            .ToListAsync(ct);
        var stats = assignments.GroupBy(a => (a.FullName, a.Unit))
            .Select(g => new ResponderStat(g.Key.FullName, g.Key.Unit, g.Count(),
                g.Any(x => x.Rating.HasValue) ? Math.Round(g.Where(x => x.Rating.HasValue).Average(x => x.Rating!.Value), 1) : null))
            .OrderByDescending(s => s.Completed).Take(8).ToList();

        return new ReportSummary(
            days, rows.Count,
            rows.Count(r => IncidentStateMachine.IsOpen(r.Status)),
            rows.Count(r => !IncidentStateMachine.IsOpen(r.Status)),
            Median.Of(rows.Where(r => r.AcknowledgedAtUtc.HasValue).Select(r => r.AcknowledgedAtUtc!.Value - r.CreatedAtUtc)),
            Median.Of(rows.Where(r => r.DispatchedAtUtc.HasValue).Select(r => r.DispatchedAtUtc!.Value - r.CreatedAtUtc)),
            Median.Of(rows.Where(r => r.ResolvedAtUtc.HasValue).Select(r => r.ResolvedAtUtc!.Value - r.CreatedAtUtc)),
            ratings.Count > 0 ? Math.Round(ratings.Average(), 1) : null, ratings.Count,
            Count(rows, r => r.Category.ToString()),
            Count(rows, r => r.Priority.ToString(), Enum.GetNames<IncidentPriority>().Reverse()),
            Count(rows, r => r.Status.ToString(), Enum.GetNames<IncidentStatus>()),
            perDay, stats);
    }
}

public sealed record UserRow(int Id, string Name, string Email, string Role, bool IsActive, DateTime CreatedAtUtc, ResponderUnit? Unit);

public sealed record CreatedStaff(string Email, string TemporaryPassword);

public class UserAdminService(AppDbContext db, UserManager<AppUser> users, AuditService audit)
{
    public const int PageSize = 15;

    public async Task<Page<UserRow>> ListAsync(string? q, string? role, int page, bool demoOnly = false, CancellationToken ct = default)
    {
        var query = db.Users.AsNoTracking().AsQueryable();
        if (demoOnly) query = query.Where(u => u.Email!.EndsWith(DemoData.DemoDomain));
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(u => u.FullName.Contains(term) || u.Email!.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(role) && Roles.All.Contains(role))
        {
            var roleId = await db.Roles.Where(r => r.Name == role).Select(r => r.Id).FirstOrDefaultAsync(ct);
            query = query.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }
        var total = await query.CountAsync(ct);
        var number = Math.Max(1, page);
        var rows = await query.OrderBy(u => u.FullName).Skip((number - 1) * PageSize).Take(PageSize).Select(u => new
        {
            u.Id, u.FullName, u.Email, u.IsActive, u.CreatedAtUtc,
            Role = db.UserRoles.Where(ur => ur.UserId == u.Id).Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name).FirstOrDefault(),
            Unit = u.ResponderProfile != null ? (ResponderUnit?)u.ResponderProfile.Unit : null
        }).ToListAsync(ct);
        return new Page<UserRow>(rows.Select(r => new UserRow(r.Id, r.FullName, r.Email ?? "", r.Role ?? "—", r.IsActive, r.CreatedAtUtc, r.Unit)).ToList(), number, PageSize, total);
    }

    public async Task<Result> SetActiveAsync(Actor actor, int userId, bool active, CancellationToken ct = default)
    {
        if (userId == actor.Id) return Result.Failure(Fail.Invalid, "You cannot deactivate your own account.");
        var user = await db.Users.Include(u => u.ResponderProfile).FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return Result.Failure(Fail.NotFound, "User not found.");
        if (!active && await HasActiveWorkAsync(user, ct))
            return Result.Failure(Fail.Conflict, "This responder has an active assignment. Re-assign it first.");

        user.IsActive = active;
        if (!active && user.ResponderProfile is { } p) p.Availability = ResponderAvailability.OffDuty;
        audit.Log(actor.Id, active ? "UserActivated" : "UserDeactivated", user.Email);
        await db.SaveChangesAsync(ct);
        if (!active) await users.UpdateSecurityStampAsync(user);
        return Result.Success();
    }

    public async Task<Result> ChangeRoleAsync(Actor actor, int userId, string role, ResponderUnit? unit, CancellationToken ct = default)
    {
        if (!Roles.All.Contains(role)) return Result.Failure(Fail.Invalid, "Unknown role.");
        if (userId == actor.Id) return Result.Failure(Fail.Invalid, "You cannot change your own role.");
        var user = await db.Users.Include(u => u.ResponderProfile).FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return Result.Failure(Fail.NotFound, "User not found.");
        if (await HasActiveWorkAsync(user, ct)) return Result.Failure(Fail.Conflict, "This responder has an active assignment. Re-assign it first.");

        var current = (await users.GetRolesAsync(user)).ToList();
        if (current.Count > 0) await users.RemoveFromRolesAsync(user, current);
        await users.AddToRoleAsync(user, role);

        if (role == Roles.Responder)
        {
            if (user.ResponderProfile is null)
                db.ResponderProfiles.Add(new ResponderProfile { UserId = user.Id, Unit = unit ?? ResponderUnit.Ambulance, Availability = ResponderAvailability.OffDuty });
            else if (unit.HasValue) user.ResponderProfile.Unit = unit.Value;
        }
        else if (user.ResponderProfile is { } p) p.Availability = ResponderAvailability.OffDuty;

        audit.Log(actor.Id, "RoleChanged", $"{user.Email}: {string.Join(",", current)} → {role}");
        await db.SaveChangesAsync(ct);
        await users.UpdateSecurityStampAsync(user);
        return Result.Success();
    }

    public async Task<Result<CreatedStaff>> CreateStaffAsync(Actor actor, string email, string fullName, string role, ResponderUnit? unit, CancellationToken ct = default)
    {
        if (role is not (Roles.Operator or Roles.Responder or Roles.Admin))
            return Result<CreatedStaff>.Failure(Fail.Invalid, "Staff accounts can be Operator, Responder or Admin.");
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            return Result<CreatedStaff>.Failure(Fail.Invalid, "Name and email are required.");
        if (await users.FindByEmailAsync(email.Trim()) is not null)
            return Result<CreatedStaff>.Failure(Fail.Conflict, "An account with that email already exists.");

        var password = TemporaryPassword();
        var user = await DbInitializer.CreateUserAsync(users, email.Trim(), fullName.Trim(), role, password);
        if (role == Roles.Responder)
            db.ResponderProfiles.Add(new ResponderProfile { UserId = user.Id, Unit = unit ?? ResponderUnit.Ambulance, Availability = ResponderAvailability.OffDuty });
        audit.Log(actor.Id, "StaffCreated", $"{user.Email} as {role}");
        await db.SaveChangesAsync(ct);
        return Result<CreatedStaff>.Success(new CreatedStaff(user.Email!, password));
    }

    public async Task<Result<CreatedStaff>> ResetPasswordAsync(Actor actor, int userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return Result<CreatedStaff>.Failure(Fail.NotFound, "User not found.");
        var password = TemporaryPassword();
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var res = await users.ResetPasswordAsync(user, token, password);
        if (!res.Succeeded) return Result<CreatedStaff>.Failure(Fail.Invalid, string.Join(" ", res.Errors.Select(e => e.Description)));
        audit.Log(actor.Id, "PasswordReset", user.Email);
        await db.SaveChangesAsync();
        return Result<CreatedStaff>.Success(new CreatedStaff(user.Email!, password));
    }

    public async Task<Page<AuditLog>> AuditAsync(int page, CancellationToken ct = default)
    {
        const int size = 25;
        var total = await db.AuditLogs.CountAsync(ct);
        var number = Math.Max(1, page);
        var items = await db.AuditLogs.AsNoTracking().Include(a => a.Actor).OrderByDescending(a => a.AtUtc)
            .Skip((number - 1) * size).Take(size).ToListAsync(ct);
        return new Page<AuditLog>(items, number, size, total);
    }

    private async Task<bool> HasActiveWorkAsync(AppUser user, CancellationToken ct)
    {
        if (user.ResponderProfile is null) return false;
        var id = user.ResponderProfile.Id;
        return await db.Assignments.AnyAsync(a => a.ResponderId == id &&
            (a.Status == AssignmentStatus.Accepted || a.Status == AssignmentStatus.EnRoute || a.Status == AssignmentStatus.OnScene), ct);
    }

    private static string TemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ", lower = "abcdefghijkmnopqrstuvwxyz", digits = "23456789", symbols = "!@#$%*?";
        var all = upper + lower + digits;
        var chars = new List<char>
        {
            upper[RandomNumberGenerator.GetInt32(upper.Length)], lower[RandomNumberGenerator.GetInt32(lower.Length)],
            digits[RandomNumberGenerator.GetInt32(digits.Length)], symbols[RandomNumberGenerator.GetInt32(symbols.Length)]
        };
        while (chars.Count < 12) chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);
        return new string(chars.OrderBy(_ => RandomNumberGenerator.GetInt32(int.MaxValue)).ToArray());
    }
}

public class DemoService(AppDbContext db, UserManager<AppUser> users, IConfiguration config)
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    public bool Enabled => config.GetValue<bool>("Demo:Enabled");
    public TimeSpan RefreshAfter => TimeSpan.FromHours(Math.Max(0.25, config.GetValue("Demo:ResetHours", 3.0)));
    public string Password => config["Demo:Password"] ?? "";

    public async Task ResetAsync(Actor? actor)
    {
        if (!Enabled) return;
        await Gate.WaitAsync();
        try
        {
            await DemoData.ResetAsync(db, users);
            if (actor is not null)
            {
                db.AuditLogs.Add(new AuditLog { ActorId = actor.Id, Action = "DemoResetRequested", AtUtc = DateTime.UtcNow });
                await db.SaveChangesAsync();
            }
        }
        finally { Gate.Release(); }
    }

    public async Task ResetIfStaleAsync()
    {
        if (!Enabled) return;
        var last = await db.AuditLogs.Where(a => a.Action == "DemoDataReset").MaxAsync(a => (DateTime?)a.AtUtc);
        if (last is null || DateTime.UtcNow - last > RefreshAfter) await ResetAsync(null);
    }
}

using System.Security.Claims;
using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Data;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Web.Services;

public enum Fail { None, NotFound, Forbidden, Invalid, Conflict }

public class Result
{
    public bool Ok => Code == Fail.None;
    public Fail Code { get; init; }
    public string? Error { get; init; }

    public static Result Success() => new();
    public static Result Failure(Fail code, string error) => new() { Code = code, Error = error };
    public static implicit operator Result((Fail code, string error) f) => Failure(f.code, f.error);
}

public sealed class Result<T> : Result
{
    public T? Value { get; init; }
    public static Result<T> Success(T value) => new() { Value = value };
    public new static Result<T> Failure(Fail code, string error) => new() { Code = code, Error = error };
}

public sealed record Page<T>(IReadOnlyList<T> Items, int Number, int Size, int Total)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(Total / (double)Size));
    public bool HasPrevious => Number > 1;
    public bool HasNext => Number < TotalPages;
}

public sealed record Actor(int Id, string Role, string Name)
{
    public bool IsOperations => Role is Roles.Admin or Roles.Operator;

    public static Actor From(ClaimsPrincipal user)
    {
        var id = int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Not signed in."));
        var role = user.FindFirstValue(ClaimTypes.Role) ?? Roles.Citizen;
        return new Actor(id, role, user.FindFirstValue(AppClaims.FullName) ?? user.Identity?.Name ?? "User");
    }
}

public static class AppClaims
{
    public const string FullName = "ess:full_name";
}

public static class IncidentAccess
{

    public static bool CanView(Actor actor, Incident incident) => actor.Role switch
    {
        Roles.Admin or Roles.Operator => true,
        Roles.Citizen => incident.ReporterId == actor.Id,
        Roles.Responder => incident.Assignments.Any(a => a.Responder.UserId == actor.Id),
        _ => false
    };
}

public class IncidentLifecycle(AppDbContext db)
{
    public bool Move(Incident incident, IncidentStatus to, IncidentEventType type, int? actorId, string? note = null)
    {
        if (!IncidentStateMachine.CanTransition(incident.Status, to)) return false;
        var from = incident.Status;
        var now = DateTime.UtcNow;
        incident.Status = to;
        switch (to)
        {
            case IncidentStatus.Triaged: incident.AcknowledgedAtUtc ??= now; break;
            case IncidentStatus.Dispatched: incident.DispatchedAtUtc ??= now; break;
            case IncidentStatus.Resolved: incident.ResolvedAtUtc = now; break;
            case IncidentStatus.Closed: incident.ClosedAtUtc = now; break;
        }
        AddEvent(incident, type, from, to, actorId, note);
        return true;
    }

    public void AddEvent(Incident incident, IncidentEventType type, IncidentStatus? from, IncidentStatus? to, int? actorId, string? note = null) =>
        incident.Events.Add(new IncidentEvent { Type = type, FromStatus = from, ToStatus = to, ActorId = actorId, Note = Trim(note), AtUtc = DateTime.UtcNow });

    public async Task<Result> SaveAsync(CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return Result.Failure(Fail.Conflict, "Someone else just updated this incident. Reload the page and try again.");
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return Result.Failure(Fail.Conflict, "That responder or incident already has an active assignment.");
        }
    }

    private static string? Trim(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(s.Trim().Length, 1000)];
}

public class AuditService(AppDbContext db)
{
    public void Log(int? actorId, string action, string? details = null) =>
        db.AuditLogs.Add(new AuditLog { ActorId = actorId, Action = action, Details = details, AtUtc = DateTime.UtcNow });
}

using Microsoft.AspNetCore.Identity;

namespace EmergencySupport.Core.Entities;

public class AppUser : IdentityUser<int>
{
    public string FullName { get; set; } = "";
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsSample { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ResponderProfile? ResponderProfile { get; set; }
}

public class AppRole : IdentityRole<int>
{
    public AppRole() { }
    public AppRole(string name) : base(name) { }
}

public class ResponderProfile
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public ResponderUnit Unit { get; set; }
    public ResponderAvailability Availability { get; set; } = ResponderAvailability.OffDuty;
    public double? LastLatitude { get; set; }
    public double? LastLongitude { get; set; }
    public DateTime? LastLocationAtUtc { get; set; }
}

public class Incident
{
    public int Id { get; set; }
    public string ReferenceCode { get; set; } = "";
    public int ReporterId { get; set; }
    public AppUser Reporter { get; set; } = null!;

    public IncidentCategory Category { get; set; }
    public IncidentPriority Priority { get; set; }
    public IncidentStatus Status { get; set; } = IncidentStatus.Submitted;
    public string Description { get; set; } = "";
    public bool InDanger { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? AddressText { get; set; }
    public string? Division { get; set; }
    public string? District { get; set; }
    public string ContactPhone { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? AcknowledgedAtUtc { get; set; }
    public DateTime? DispatchedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public List<IncidentEvent> Events { get; set; } = [];
    public List<Assignment> Assignments { get; set; } = [];
    public Feedback? Feedback { get; set; }

    public bool HasLocation => Latitude.HasValue && Longitude.HasValue;
}

public class IncidentEvent
{
    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Incident Incident { get; set; } = null!;
    public IncidentEventType Type { get; set; }
    public IncidentStatus? FromStatus { get; set; }
    public IncidentStatus? ToStatus { get; set; }
    public int? ActorId { get; set; }
    public AppUser? Actor { get; set; }
    public string? Note { get; set; }
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
}

public class Assignment
{
    public static readonly AssignmentStatus[] ActiveStatuses =
        [AssignmentStatus.Offered, AssignmentStatus.Accepted, AssignmentStatus.EnRoute, AssignmentStatus.OnScene];

    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Incident Incident { get; set; } = null!;
    public int ResponderId { get; set; }
    public ResponderProfile Responder { get; set; } = null!;
    public AssignmentStatus Status { get; set; } = AssignmentStatus.Offered;
    public int AssignedById { get; set; }
    public AppUser AssignedBy { get; set; } = null!;

    public DateTime OfferedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? AcceptedAtUtc { get; set; }
    public DateTime? ArrivedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public bool IsActive => ActiveStatuses.Contains(Status);
}

public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string Message { get; set; } = "";
    public int? IncidentId { get; set; }
    public Incident? Incident { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Feedback
{
    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Incident Incident { get; set; } = null!;
    public int ReporterId { get; set; }
    public AppUser Reporter { get; set; } = null!;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public int Id { get; set; }
    public int? ActorId { get; set; }
    public AppUser? Actor { get; set; }
    public string Action { get; set; } = "";
    public string? Details { get; set; }
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
}

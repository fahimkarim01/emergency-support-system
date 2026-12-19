namespace EmergencySupport.Core;

public enum IncidentCategory { Medical, Fire, Police, Accident, Disaster, Other, WomenChildSafety, MissingPerson, WaterRescue }

public enum IncidentPriority { Low, Medium, High, Critical }

public enum IncidentStatus
{
    Submitted,
    Triaged,
    Dispatched,
    EnRoute,
    OnScene,
    Resolved,
    Closed,
    Rejected,
    Cancelled
}

public enum AssignmentStatus { Offered, Accepted, Declined, EnRoute, OnScene, Completed, Cancelled }

public enum ResponderUnit { Ambulance, Fire, Police, Rescue }

public enum ResponderAvailability { Available, Busy, OffDuty }

public enum IncidentEventType
{
    Submitted,
    Triaged,
    PriorityChanged,
    Offered,
    OfferCancelled,
    Accepted,
    Declined,
    EnRoute,
    OnScene,
    Resolved,
    Closed,
    Rejected,
    Cancelled,
    Unassigned,
    Note
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Operator = "Operator";
    public const string Responder = "Responder";
    public const string Citizen = "Citizen";

    public const string Operations = Admin + "," + Operator;

    public static readonly string[] All = [Admin, Operator, Responder, Citizen];
}

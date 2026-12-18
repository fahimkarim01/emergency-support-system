using System.ComponentModel.DataAnnotations;
using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using EmergencySupport.Web.Services;

namespace EmergencySupport.Web.Models;

public sealed class LoginVm
{
    [Required(ErrorMessage = "Enter your email address."), EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Enter your password."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public sealed class RegisterVm
{
    [Required(ErrorMessage = "Enter your full name."), StringLength(120, MinimumLength = 2)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Enter your email address."), EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Enter a phone number responders can reach."), StringLength(30, MinimumLength = 6),
     RegularExpression(@"^[0-9+\-\s()]+$", ErrorMessage = "Use digits, spaces, + or - only.")]
    [Display(Name = "Phone number")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Choose a password."), StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters, including a number."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Repeat your password."), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class ProfileVm
{
    [Required(ErrorMessage = "Enter your full name."), StringLength(120, MinimumLength = 2)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Enter a phone number."), StringLength(30, MinimumLength = 6),
     RegularExpression(@"^[0-9+\-\s()]+$", ErrorMessage = "Use digits, spaces, + or - only.")]
    [Display(Name = "Phone number")]
    public string Phone { get; set; } = "";

    [StringLength(300)]
    public string? Address { get; set; }

    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public bool IsDemoAccount { get; set; }
}

public sealed class ChangePasswordVm
{
    [Required(ErrorMessage = "Enter your current password."), DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string Current { get; set; } = "";

    [Required(ErrorMessage = "Choose a new password."), StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters, including a number."), DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string New { get; set; } = "";

    [Required(ErrorMessage = "Repeat the new password."), DataType(DataType.Password), Compare(nameof(New), ErrorMessage = "The passwords do not match.")]
    [Display(Name = "Confirm new password")]
    public string Confirm { get; set; } = "";
}

public sealed class LandingVm
{
    public bool Demo { get; init; }
    public string EmergencyNumber { get; init; } = "999";
}

public sealed class MyRequestsVm
{
    public required Page<IncidentListItem> Page { get; init; }
    public string View { get; init; } = "all";
    public string? Q { get; init; }
    public IncidentListItem? Active { get; init; }
}

public sealed class IncidentDetailsVm
{
    public required Incident Incident { get; init; }
    public Assignment? ActiveAssignment { get; init; }
    public bool CanCancel { get; init; }
    public bool CanFeedback { get; init; }
}

public sealed class QueueVm
{
    public required QueueFilter Filter { get; init; }
    public required Page<QueueRow> Page { get; init; }
    public required QueueSummary Summary { get; init; }
}

public sealed class OperatorIncidentVm
{
    public required Incident Incident { get; init; }
    public required IReadOnlyList<ResponderOption> Options { get; init; }
    public Assignment? ActiveAssignment { get; init; }
    public bool CanTriage { get; init; }
    public bool CanOffer { get; init; }
}

public sealed class ResponderIncidentVm
{
    public required Incident Incident { get; init; }
    public required Assignment Assignment { get; init; }
}

public sealed class UsersVm
{
    public required Page<UserRow> Page { get; init; }
    public string? Q { get; init; }
    public string? Role { get; init; }
    public bool DemoMode { get; init; }
}

public sealed class CreateStaffVm
{
    [Required(ErrorMessage = "Enter the person's full name."), StringLength(120, MinimumLength = 2)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Enter an email address."), EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Choose a role.")]
    public string Role { get; set; } = Roles.Responder;

    [Display(Name = "Responder unit")]
    public ResponderUnit Unit { get; set; } = ResponderUnit.Ambulance;

    public CreatedStaff? Created { get; set; }
}

public sealed class NotificationsVm
{
    public required Page<NotificationItem> Page { get; init; }
    public bool UnreadOnly { get; init; }
}

public sealed record PagerVm(int Number, int TotalPages, int Total, Func<int, string> Href);

using System.ComponentModel.DataAnnotations;
using CampusIdentitySystem.Localization;

namespace CampusIdentitySystem.ViewModels;

/// <summary>Профиль бетіндегі көрсетілетін деректер (тек оқу үшін).</summary>
public class ProfileViewModel
{
    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public string Initials => Avatar.Initials(FirstName, LastName);

    public EditProfileViewModel Edit { get; init; } = new();
}

/// <summary>
/// Профильді өңдеуге арналған жеке модель: тек FirstName және LastName.
/// Email, Role, PasswordHash сияқты өрістер мұнда жоқ, сондықтан оларды форма арқылы өзгерту мүмкін емес.
/// </summary>
public class EditProfileViewModel
{
    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(50, MinimumLength = 2, ErrorMessage = ValidationMessages.StringLength)]
    [Display(Name = "Field_FirstName")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(50, MinimumLength = 2, ErrorMessage = ValidationMessages.StringLength)]
    [Display(Name = "Field_LastName")]
    public string LastName { get; set; } = string.Empty;
}

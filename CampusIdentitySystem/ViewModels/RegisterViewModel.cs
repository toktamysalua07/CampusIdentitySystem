using System.ComponentModel.DataAnnotations;
using CampusIdentitySystem.Localization;

namespace CampusIdentitySystem.ViewModels;

/// <summary>
/// Тіркелу формасының моделі. Мұнда Role өрісі әдейі жоқ: рөлді тек сервер тағайындайды,
/// сондықтан формаға жалған "Role=Admin" параметрін қосу ешқандай әсер етпейді (overposting қорғанысы).
/// </summary>
public class RegisterViewModel
{
    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(50, MinimumLength = 2, ErrorMessage = ValidationMessages.StringLength)]
    [Display(Name = "Field_FirstName")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(50, MinimumLength = 2, ErrorMessage = ValidationMessages.StringLength)]
    [Display(Name = "Field_LastName")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [EmailAddress(ErrorMessage = ValidationMessages.Email)]
    [StringLength(256, ErrorMessage = ValidationMessages.StringLengthMax)]
    [DataType(DataType.EmailAddress)]
    [Display(Name = "Field_Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = ValidationMessages.PasswordLength)]
    [DataType(DataType.Password)]
    [Display(Name = "Field_Password")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = ValidationMessages.PasswordCompare)]
    [Display(Name = "Field_ConfirmPassword")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

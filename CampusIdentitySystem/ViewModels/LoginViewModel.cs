using System.ComponentModel.DataAnnotations;
using CampusIdentitySystem.Localization;

namespace CampusIdentitySystem.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = ValidationMessages.Required)]
    [EmailAddress(ErrorMessage = ValidationMessages.Email)]
    [StringLength(256, ErrorMessage = ValidationMessages.StringLengthMax)]
    [DataType(DataType.EmailAddress)]
    [Display(Name = "Field_Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = ValidationMessages.Required)]
    [StringLength(100, ErrorMessage = ValidationMessages.StringLengthMax)]
    [DataType(DataType.Password)]
    [Display(Name = "Field_Password")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Field_RememberMe")]
    public bool RememberMe { get; set; }
}

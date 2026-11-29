namespace CampusIdentitySystem.Localization;

/// <summary>
/// DataAnnotations хабарламаларының ресурс кілттері. Мәтіндер .resx файлдарынан алынады.
/// {0} — өріс атауы, {1} — максимум, {2} — минимум.
/// </summary>
public static class ValidationMessages
{
    public const string Required = "Validation_Required";
    public const string StringLength = "Validation_StringLength";
    public const string StringLengthMax = "Validation_StringLengthMax";
    public const string Email = "Validation_Email";
    public const string PasswordLength = "Validation_PasswordLength";
    public const string PasswordCompare = "Validation_PasswordCompare";
}

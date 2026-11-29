using System.Globalization;

namespace CampusIdentitySystem.Localization;

public static class CultureSettings
{
    public const string Kazakh = "kk-KZ";
    public const string Russian = "ru-RU";
    public const string English = "en-US";

    public const string DefaultCulture = Kazakh;

    public static readonly IReadOnlyList<string> SupportedCultureNames = [Kazakh, Russian, English];

    /// <summary>Тіл ауыстырғышта көрсетілетін атаулар (әр тіл өз атауымен жазылады).</summary>
    public static readonly IReadOnlyList<(string Culture, string NativeName, string Short)> Languages =
    [
        (Kazakh, "Қазақша", "ҚАЗ"),
        (Russian, "Русский", "РУС"),
        (English, "English", "ENG")
    ];

    public static CultureInfo[] SupportedCultures() =>
        SupportedCultureNames.Select(name => new CultureInfo(name)).ToArray();

    public static bool IsSupported(string? culture) =>
        culture is not null && SupportedCultureNames.Contains(culture);
}

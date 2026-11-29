namespace CampusIdentitySystem.ViewModels;

/// <summary>Студенттер тізіміндегі бір жол. Тек қажетті деректер ғана көрсетіледі.</summary>
public class StudentViewModel
{
    /// <summary>Тек Admin үшін толтырылады (жою формасына қажет).</summary>
    public string? Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    /// <summary>Тек Admin үшін толтырылады — қарапайым студентке басқалардың email-і көрсетілмейді.</summary>
    public string? Email { get; set; }

    public DateTime CreatedAt { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public string Initials => Avatar.Initials(FirstName, LastName);
}

public class StudentDirectoryViewModel
{
    public const string SortNameAsc = "name_asc";
    public const string SortNameDesc = "name_desc";
    public const string SortNewest = "date_desc";
    public const string SortOldest = "date_asc";

    public static readonly IReadOnlyList<string> SortOptions = [SortNameAsc, SortNameDesc, SortNewest, SortOldest];

    public IReadOnlyList<StudentViewModel> Students { get; init; } = [];

    public string? Search { get; init; }

    public string Sort { get; init; } = SortNameAsc;

    public int Page { get; init; } = 1;

    public int PageSize { get; init; }

    public int TotalPages { get; init; } = 1;

    /// <summary>Іздеу сүзгісінен кейінгі студенттер саны.</summary>
    public int FilteredCount { get; init; }

    /// <summary>Жүйедегі барлық студенттер саны.</summary>
    public int TotalStudents { get; init; }

    public bool IsAdmin { get; init; }

    public int FirstItemNumber => FilteredCount == 0 ? 0 : (Page - 1) * PageSize + 1;

    public int LastItemNumber => Math.Min(Page * PageSize, FilteredCount);
}

public static class Avatar
{
    public static string Initials(string? firstName, string? lastName)
    {
        static string First(string? value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty : char.ToUpperInvariant(value.Trim()[0]).ToString();

        var initials = First(firstName) + First(lastName);
        return initials.Length == 0 ? "?" : initials;
    }

    /// <summary>Аватар түсін тұрақты таңдайды (6 палитра класының бірі).</summary>
    public static int Tone(string? seed)
    {
        if (string.IsNullOrEmpty(seed))
        {
            return 0;
        }

        var hash = 0;
        foreach (var ch in seed)
        {
            hash = unchecked(hash * 31 + ch);
        }

        return Math.Abs(hash % 6);
    }
}

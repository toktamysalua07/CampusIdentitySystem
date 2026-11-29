namespace CampusIdentitySystem.ViewModels;

/// <summary>Жеке басқару тақтасы (Student және Admin).</summary>
public class DashboardViewModel
{
    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    public bool IsAdmin { get; init; }

    public DateTime CreatedAt { get; init; }

    public int TotalStudents { get; init; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public string Initials => Avatar.Initials(FirstName, LastName);
}

/// <summary>Әкімші тақтасы — барлық сандар дерекқордан нақты есептеледі.</summary>
public class AdminDashboardViewModel
{
    public int TotalUsers { get; init; }

    public int TotalStudents { get; init; }

    public int TotalAdmins { get; init; }

    public int NewStudentsLast7Days { get; init; }

    public IReadOnlyList<RecentRegistrationViewModel> RecentRegistrations { get; init; } = [];
}

public class RecentRegistrationViewModel
{
    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string? Role { get; init; }

    public DateTime CreatedAt { get; init; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public string Initials => Avatar.Initials(FirstName, LastName);
}

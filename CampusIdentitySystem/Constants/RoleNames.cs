namespace CampusIdentitySystem.Constants;

/// <summary>
/// Рөлдердің техникалық атаулары. Бұл мәндер дерекқорда сақталады және
/// [Authorize(Roles = ...)] атрибуттарында қолданылады, сондықтан аударылмайды.
/// </summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Student = "Student";

    public static readonly IReadOnlyList<string> All = [Admin, Student];
}

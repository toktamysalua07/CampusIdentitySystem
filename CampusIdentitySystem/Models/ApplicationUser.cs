using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace CampusIdentitySystem.Models;

/// <summary>
/// Жүйе пайдаланушысы. IdentityUser базалық класы Email, UserName, PasswordHash,
/// SecurityStamp, Lockout сияқты өрістерді береді; біз тек профиль өрістерін қосамыз.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    /// <summary>Тіркелген уақыты (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
}

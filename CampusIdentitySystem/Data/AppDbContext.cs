using CampusIdentitySystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusIdentitySystem.Data;

/// <summary>
/// IdentityDbContext AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims,
/// AspNetRoleClaims, AspNetUserLogins және AspNetUserTokens кестелерін сипаттайды.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public const int NameMaxLength = 50;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(u => u.FirstName).HasMaxLength(NameMaxLength).IsRequired();
            user.Property(u => u.LastName).HasMaxLength(NameMaxLength).IsRequired();

            // SQLite DateTime.Kind мәнін сақтамайды, сондықтан оқылған мәнді UTC деп белгілейміз.
            user.Property(u => u.CreatedAt)
                .HasConversion(
                    value => value.ToUniversalTime(),
                    value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
                .IsRequired();

            user.HasIndex(u => u.CreatedAt);
        });
    }

    /// <summary>Берілген рөлдегі пайдаланушылар санын дерекқор деңгейінде есептейді.</summary>
    public Task<int> CountUsersInRoleAsync(string roleName, CancellationToken cancellationToken = default) =>
        UserRoles.CountAsync(
            userRole => Roles.Any(role => role.Id == userRole.RoleId && role.Name == roleName),
            cancellationToken);
}

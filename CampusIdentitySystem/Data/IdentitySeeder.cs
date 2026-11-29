using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusIdentitySystem.Data;

/// <summary>
/// Іске қосылғанда Admin және Student рөлдерін, ал конфигурацияда берілсе — бастапқы
/// Admin аккаунтын жасайды. Әрекеттер идемпотентті: қайта іске қосу көшірме жасамайды.
/// </summary>
public static class IdentitySeeder
{
    public const string SeedAdminSection = "SeedAdmin";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentitySeeder).FullName!);
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        if (!await EnsureRolesAsync(roleManager, logger))
        {
            // Рөлдер толық жасалмаса, Admin аккаунтын рөлсіз қалдырмау үшін оны жасамаймыз.
            logger.LogError("Not all roles exist. Seed Admin account creation was skipped.");
            return;
        }

        await EnsureAdminAsync(services, logger, cancellationToken);
    }

    /// <returns>Барлық рөлдер бар болса — true.</returns>
    private static async Task<bool> EnsureRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
        var allRolesExist = true;
        foreach (var roleName in RoleNames.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (result.Succeeded)
            {
                logger.LogInformation("Role {Role} created.", roleName);
            }
            else
            {
                allRolesExist = false;
                logger.LogError("Role {Role} could not be created: {Errors}", roleName, DescribeErrors(result));
            }
        }

        return allRolesExist;
    }

    private static async Task EnsureAdminAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var section = configuration.GetSection(SeedAdminSection);
        var email = section["Email"]?.Trim();
        var password = section["Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning(
                "SeedAdmin:Email or SeedAdmin:Password is not configured. Roles were created, but no Admin account was seeded. " +
                "Configure them with User Secrets or environment variables.");
            return;
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (await userManager.IsInRoleAsync(existing, RoleNames.Admin))
            {
                logger.LogInformation("Seed Admin account already exists ({UserId}). Nothing to do.", existing.Id);
            }
            else
            {
                // Бар Student аккаунтын ешқашан үнсіз Admin етпейміз.
                logger.LogWarning(
                    "A non-admin account with the configured SeedAdmin:Email already exists ({UserId}). " +
                    "It was NOT promoted to Admin. Use a different SeedAdmin:Email.", existing.Id);
            }

            return;
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = Limit(section["FirstName"], "System"),
            LastName = Limit(section["LastName"], "Administrator"),
            CreatedAt = DateTime.UtcNow
        };

        // Аккаунт жасау мен рөл беру бір транзакцияда: рөл берілмесе, аккаунт та сақталмайды.
        var db = services.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
            {
                var rolledBack = await TryRollbackAsync(transaction, db, logger);
                logger.LogError("Seed Admin account could not be created: {Errors}. Rollback succeeded: {RolledBack}",
                    DescribeErrors(createResult), rolledBack);
                return;
            }

            var roleResult = await userManager.AddToRoleAsync(admin, RoleNames.Admin);
            if (!roleResult.Succeeded)
            {
                var rolledBack = await TryRollbackAsync(transaction, db, logger);
                logger.LogError("Seed Admin role assignment failed: {Errors}. Rollback succeeded: {RolledBack}",
                    DescribeErrors(roleResult), rolledBack);
                return;
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var rolledBack = await TryRollbackAsync(transaction, db, logger);
            logger.LogError(exception, "Seed Admin creation failed with an exception. Rollback succeeded: {RolledBack}", rolledBack);
            return;
        }

        logger.LogInformation("Seed Admin account created ({UserId}).", admin.Id);
    }

    private static async Task<bool> TryRollbackAsync(
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction, AppDbContext db, ILogger logger)
    {
        try
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogCritical(exception, "Seed Admin transaction rollback failed. Check the database for an Admin account without a role.");
            return false;
        }
    }

    private static string Limit(string? value, string fallback)
    {
        var text = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        return text.Length > AppDbContext.NameMaxLength ? text[..AppDbContext.NameMaxLength] : text;
    }

    // Журналға тек қате кодтары жазылады — құпия сөз немесе басқа құпия мәндер жазылмайды.
    private static string DescribeErrors(IdentityResult result) =>
        string.Join(", ", result.Errors.Select(error => error.Code));
}

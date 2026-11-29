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

        await EnsureRolesAsync(roleManager, logger);
        await EnsureAdminAsync(services, logger, cancellationToken);
    }

    private static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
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
                logger.LogError("Role {Role} could not be created: {Errors}", roleName, DescribeErrors(result));
            }
        }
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

        var createResult = await userManager.CreateAsync(admin, password);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogError("Seed Admin account could not be created: {Errors}", DescribeErrors(createResult));
            return;
        }

        var roleResult = await userManager.AddToRoleAsync(admin, RoleNames.Admin);
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogError("Seed Admin role assignment failed, account creation rolled back: {Errors}", DescribeErrors(roleResult));
            return;
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Seed Admin account created ({UserId}).", admin.Id);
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

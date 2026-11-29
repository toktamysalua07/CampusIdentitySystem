using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Data;
using CampusIdentitySystem.Models;
using CampusIdentitySystem.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusIdentitySystem.Tests;

/// <summary>Рөлдерді seed жасаудың идемпотенттілігі (S16).</summary>
public class SeedingTests(CampusAppFactory factory) : IClassFixture<CampusAppFactory>
{
    [Fact]
    public async Task S16_RoleSeeding_IsIdempotent()
    {
        _ = factory.CreateBrowserClient(); // қосымшаны іске қосу = бірінші seed

        // Seed-ті тағы екі рет қолмен шақырамыз (қайта іске қосуды имитациялау).
        for (var i = 0; i < 2; i++)
        {
            using var scope = factory.Services.CreateScope();
            await IdentitySeeder.SeedAsync(scope.ServiceProvider);
        }

        using var check = factory.Services.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<AppDbContext>();
        var roleNames = await db.Roles.Select(r => r.Name!).OrderBy(n => n).ToListAsync();
        Assert.Equal([RoleNames.Admin, RoleNames.Student], roleNames);

        var admins = await check.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().GetUsersInRoleAsync(RoleNames.Admin);
        Assert.Single(admins, a => a.Email == CampusAppFactory.AdminEmail);
    }

    [Fact]
    public async Task S16_ExistingStudent_IsNotPromoted_WhenSeedAdminEmailMatches()
    {
        var studentEmail = $"promote.{Guid.NewGuid():N}@campus.example";
        var student = await factory.CreateUserAsync(studentEmail);

        // Сол дерекқорды қолданатын, бірақ SeedAdmin:Email = студенттің email-і болатын қосымша.
        using var reconfigured = factory.WithWebHostBuilder(builder => builder.UseSetting("SeedAdmin:Email", studentEmail));
        _ = reconfigured.CreateClient();

        var roles = await factory.WithUserManagerAsync(async users => await users.GetRolesAsync((await users.FindByIdAsync(student.Id))!));
        Assert.Equal([RoleNames.Student], roles);
    }
}

public class SeedingWithoutAdminTests(NoAdminAppFactory factory) : IClassFixture<NoAdminAppFactory>
{
    [Fact]
    public async Task S16_WithoutSeedAdminConfig_RolesAreCreated_ButNoAdminAccount()
    {
        _ = factory.CreateBrowserClient();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(2, await db.Roles.CountAsync());
        Assert.Equal(0, await db.CountUsersInRoleAsync(RoleNames.Admin));
        Assert.Equal(0, await db.Users.CountAsync());
    }
}

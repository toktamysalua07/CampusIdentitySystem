using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace CampusIdentitySystem.Tests.Infrastructure;

/// <summary>
/// Әр тест класына жеке (оқшауланған) уақытша SQLite дерекқоры бар қосымша.
/// Миграциялар іске қосылғанда қолданылады, рөлдер мен тест Admin-і seed жасалады.
/// </summary>
public class CampusAppFactory : WebApplicationFactory<Program>
{
    // Тек тестке арналған ойдан шығарылған деректер.
    public const string AdminEmail = "admin.test@campus.example";
    public const string AdminPassword = "Test#Admin2026";
    public const string StudentPassword = "Student#2026";

    public string DatabasePath { get; } =
        Path.Combine(Path.GetTempPath(), $"campus-identity-tests-{Guid.NewGuid():N}.db");

    protected virtual string? SeedAdminEmail => AdminEmail;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={DatabasePath}");
        builder.UseSetting("SeedAdmin:Email", SeedAdminEmail ?? string.Empty);
        builder.UseSetting("SeedAdmin:Password", SeedAdminEmail is null ? string.Empty : AdminPassword);
        builder.UseSetting("SeedAdmin:FirstName", "Test");
        builder.UseSetting("SeedAdmin:LastName", "Admin");
    }

    public HttpClient CreateBrowserClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = true
    });

    /// <summary>UserManager арқылы тікелей Student (немесе Admin) аккаунтын жасайды.</summary>
    public async Task<ApplicationUser> CreateUserAsync(string email, string role = RoleNames.Student,
        string firstName = "Test", string lastName = "Student", string password = StudentPassword)
    {
        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = email, Email = email, FirstName = firstName, LastName = lastName };
        var created = await userManager.CreateAsync(user, password);
        Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(e => e.Code)));
        var added = await userManager.AddToRoleAsync(user, role);
        Assert.True(added.Succeeded, string.Join(", ", added.Errors.Select(e => e.Code)));
        return user;
    }

    public async Task<T> WithUserManagerAsync<T>(Func<UserManager<ApplicationUser>, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { DatabasePath, DatabasePath + "-wal", DatabasePath + "-shm" })
        {
            try { File.Delete(path); } catch (IOException) { /* уақытша файл, кейін өшіріледі */ }
        }
    }
}

/// <summary>SeedAdmin конфигурациясы жоқ қосымша — Admin жасалмауы тиіс.</summary>
public class NoAdminAppFactory : CampusAppFactory
{
    protected override string? SeedAdminEmail => null;
}

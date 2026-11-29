using System.Net;
using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Models;
using CampusIdentitySystem.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CampusIdentitySystem.Tests;

/// <summary>
/// Тіркелудің атомарлығы: CreateAsync сәтті, бірақ AddToRoleAsync сәтсіз болса,
/// транзакция кері қайтарылуы, рөлсіз аккаунт қалмауы және пайдаланушы кірмеуі тиіс.
/// </summary>
public class RegistrationAtomicityTests(CampusAppFactory factory) : IClassFixture<CampusAppFactory>
{
    private static string NewEmail(string prefix) => $"{prefix}.{Guid.NewGuid():N}@campus.example";

    /// <summary>UserManager-ді тек AddToRoleAsync сәтсіз болатын нұсқамен ауыстырады (CreateAsync шынайы орындалады).</summary>
    private HttpClient ClientWithRoleFailure<TManager>() where TManager : UserManager<ApplicationUser>
    {
        var failing = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<UserManager<ApplicationUser>, TManager>()));
        return failing.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true
        });
    }

    private async Task<(bool Exists, int Count)> FindAsync(string email) =>
        await factory.WithUserManagerAsync(async users =>
            (await users.FindByEmailAsync(email) is not null,
             users.Users.Count(u => u.NormalizedEmail == email.ToUpperInvariant())));

    [Fact]
    public async Task Successful_Registration_CommitsUser_AndStudentRole()
    {
        var client = factory.CreateBrowserClient();
        var email = NewEmail("atomic.ok");

        var response = await client.RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Dashboard", response.LocationPath());
        var roles = await factory.WithUserManagerAsync(async users => await users.GetRolesAsync((await users.FindByEmailAsync(email))!));
        Assert.Equal([RoleNames.Student], roles);
    }

    [Fact]
    public async Task FailedRoleAssignment_AfterSuccessfulCreate_RollsBack_AndDoesNotSignIn()
    {
        var client = ClientWithRoleFailure<RoleResultFailingUserManager>();
        var email = NewEmail("atomic.rolefail");

        var response = await client.RegisterAsync(email);

        // Форма қауіпсіз, локализацияланған хабарламамен қайтарылады — Dashboard-қа бағыттау жоқ.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("тіркелу тоқтатылды", html); // Register_RoleFailed (kk)
        Assert.DoesNotContain("SimulatedRoleFailure", html); // ішкі қате коды көрсетілмейді

        // Жартылай тіркелген аккаунт қалмады.
        Assert.Equal((false, 0), await FindAsync(email));

        // Пайдаланушы жүйеге кірмеді: auth cookie жоқ, Dashboard → Login.
        Assert.False(response.Headers.TryGetValues("Set-Cookie", out var cookies) &&
                     cookies.Any(cookie => cookie.StartsWith("CampusIdentity.Auth=")));
        var dashboard = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, dashboard.StatusCode);
        Assert.StartsWith("/Account/Login", dashboard.LocationPath());
    }

    [Fact]
    public async Task ExceptionDuringRoleAssignment_IsHandled_AndNoPartialAccountRemains()
    {
        var client = ClientWithRoleFailure<RoleThrowingUserManager>();
        var email = NewEmail("atomic.throw");

        var response = await client.RegisterAsync(email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // 500 емес
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Тіркелуді аяқтау мүмкін болмады", html); // Register_Failed (kk)
        Assert.DoesNotContain("Simulated database failure", html); // ерекше жағдай мәтіні ашылмайды
        Assert.Equal((false, 0), await FindAsync(email));
    }

    [Fact]
    public async Task AfterFailedAttempt_SameEmail_CanRegisterNormally()
    {
        var email = NewEmail("atomic.retry");
        var failingClient = ClientWithRoleFailure<RoleResultFailingUserManager>();
        Assert.Equal(HttpStatusCode.OK, (await failingClient.RegisterAsync(email)).StatusCode);

        // Rollback толық болғандықтан, email «бос емес» деп қабылданбайды.
        var response = await factory.CreateBrowserClient().RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal((true, 1), await FindAsync(email));
    }
}

/// <summary>AddToRoleAsync IdentityResult.Failed қайтарады (мысалы, сақтау сәтсіз болды).</summary>
public sealed class RoleResultFailingUserManager(
    IUserStore<ApplicationUser> store, IOptions<IdentityOptions> options, IPasswordHasher<ApplicationUser> hasher,
    IEnumerable<IUserValidator<ApplicationUser>> userValidators, IEnumerable<IPasswordValidator<ApplicationUser>> passwordValidators,
    ILookupNormalizer normalizer, IdentityErrorDescriber errors, IServiceProvider services, ILogger<UserManager<ApplicationUser>> logger)
    : UserManager<ApplicationUser>(store, options, hasher, userValidators, passwordValidators, normalizer, errors, services, logger)
{
    public override Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role) =>
        Task.FromResult(IdentityResult.Failed(new IdentityError { Code = "SimulatedRoleFailure", Description = "Simulated role failure" }));
}

/// <summary>AddToRoleAsync ерекше жағдай лақтырады (мысалы, дерекқор қатесі).</summary>
public sealed class RoleThrowingUserManager(
    IUserStore<ApplicationUser> store, IOptions<IdentityOptions> options, IPasswordHasher<ApplicationUser> hasher,
    IEnumerable<IUserValidator<ApplicationUser>> userValidators, IEnumerable<IPasswordValidator<ApplicationUser>> passwordValidators,
    ILookupNormalizer normalizer, IdentityErrorDescriber errors, IServiceProvider services, ILogger<UserManager<ApplicationUser>> logger)
    : UserManager<ApplicationUser>(store, options, hasher, userValidators, passwordValidators, normalizer, errors, services, logger)
{
    public override Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role) =>
        throw new InvalidOperationException("Simulated database failure");
}

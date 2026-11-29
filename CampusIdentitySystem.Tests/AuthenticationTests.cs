using System.Net;
using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Tests.Infrastructure;

namespace CampusIdentitySystem.Tests;

/// <summary>Тіркелу, кіру және шығу сценарийлері (S01–S08, S15).</summary>
public class AuthenticationTests(CampusAppFactory factory) : IClassFixture<CampusAppFactory>
{
    private static string NewEmail(string prefix) => $"{prefix}.{Guid.NewGuid():N}@campus.example";

    // ---------------------------------------------------------------- S01
    [Theory]
    [InlineData("/Dashboard")]
    [InlineData("/Students")]
    [InlineData("/Profile")]
    [InlineData("/Admin")]
    public async Task S01_Guest_IsRedirectedToLogin_FromProtectedPages(string url)
    {
        var client = factory.CreateBrowserClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login?ReturnUrl=" + Uri.EscapeDataString(url), response.LocationPath());
    }

    // ---------------------------------------------------------------- S02
    [Fact]
    public async Task S02_ValidRegistration_CreatesUser_AssignsStudentRole_AndSignsIn()
    {
        var client = factory.CreateBrowserClient();
        var email = NewEmail("valid");

        var response = await client.RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Dashboard", response.LocationPath());

        var (exists, roles, hash) = await factory.WithUserManagerAsync(async users =>
        {
            var user = await users.FindByEmailAsync(email);
            return (user is not null, user is null ? [] : await users.GetRolesAsync(user), user?.PasswordHash);
        });
        Assert.True(exists);
        Assert.Equal([RoleNames.Student], roles);
        Assert.False(string.IsNullOrEmpty(hash));
        Assert.DoesNotContain(CampusAppFactory.StudentPassword, hash);

        var dashboard = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
    }

    // ---------------------------------------------------------------- S03
    [Theory]
    [InlineData("", "", "", "", "")]
    [InlineData("Айгерім", "Сәрсенова", "not-an-email", CampusAppFactory.StudentPassword, CampusAppFactory.StudentPassword)]
    [InlineData("А", "Сәрсенова", "short.name@campus.example", CampusAppFactory.StudentPassword, CampusAppFactory.StudentPassword)]
    public async Task S03_EmptyOrInvalidRegistration_IsRejected(string first, string last, string email, string password, string confirm)
    {
        var client = factory.CreateBrowserClient();
        var usersBefore = await factory.WithUserManagerAsync(users => Task.FromResult(users.Users.Count()));

        var response = await client.RegisterAsync(email, password, confirm, first, last);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // форма қателермен қайта көрсетіледі
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("field-validation-error", html);
        var usersAfter = await factory.WithUserManagerAsync(users => Task.FromResult(users.Users.Count()));
        Assert.Equal(usersBefore, usersAfter);
    }

    // ---------------------------------------------------------------- S04
    [Fact]
    public async Task S04_DuplicateEmail_IsRejected()
    {
        var email = NewEmail("duplicate");
        await factory.CreateUserAsync(email);
        var client = factory.CreateBrowserClient();

        var response = await client.RegisterAsync(email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("бұрыннан тіркелген", html); // қазақша Identity қатесі (DuplicateEmail)
        var count = await factory.WithUserManagerAsync(users =>
            Task.FromResult(users.Users.Count(u => u.NormalizedEmail == email.ToUpperInvariant())));
        Assert.Equal(1, count);
    }

    // ---------------------------------------------------------------- S05
    [Theory]
    [InlineData("short1!", "short1!")]              // 8-ден қысқа
    [InlineData("alllowercase1!", "alllowercase1!")] // бас әріп жоқ
    [InlineData("NoDigitsHere!", "NoDigitsHere!")]   // цифр жоқ
    [InlineData("NoSpecial123", "NoSpecial123")]     // арнайы таңба жоқ
    [InlineData("Student#2026", "Student#2027")]     // сәйкес емес
    public async Task S05_WeakOrMismatchedPassword_IsRejected(string password, string confirm)
    {
        var client = factory.CreateBrowserClient();
        var email = NewEmail("weak");

        var response = await client.RegisterAsync(email, password, confirm);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("field-validation-error", html);
        var exists = await factory.WithUserManagerAsync(async users => await users.FindByEmailAsync(email) is not null);
        Assert.False(exists);
    }

    // ---------------------------------------------------------------- S06
    [Fact]
    public async Task S06_ForgedRoleAdminParameter_DoesNotGrantAdmin()
    {
        var client = factory.CreateBrowserClient();
        var email = NewEmail("forged");

        var response = await client.RegisterAsync(email, extraFields:
        [
            new("Role", RoleNames.Admin),
            new("Roles", RoleNames.Admin),
            new("IsAdmin", "true")
        ]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var roles = await factory.WithUserManagerAsync(async users => await users.GetRolesAsync((await users.FindByEmailAsync(email))!));
        Assert.Equal([RoleNames.Student], roles);

        var admin = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, admin.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", admin.LocationPath());
    }

    // ---------------------------------------------------------------- S07
    [Fact]
    public async Task S07_ValidLogin_Succeeds()
    {
        var email = NewEmail("login");
        await factory.CreateUserAsync(email);
        var client = factory.CreateBrowserClient();

        var response = await client.LoginAsync(email, CampusAppFactory.StudentPassword);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Dashboard", response.LocationPath());
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("CampusIdentity.Auth=") && c.Contains("httponly") && c.Contains("secure"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Dashboard")).StatusCode);
    }

    [Fact]
    public async Task S07_Login_WithExternalReturnUrl_RedirectsLocallyOnly()
    {
        var email = NewEmail("redirect");
        await factory.CreateUserAsync(email);
        var client = factory.CreateBrowserClient();

        var response = await client.LoginAsync(email, CampusAppFactory.StudentPassword, "https://evil.example/phish");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Dashboard", response.LocationPath());
    }

    // ---------------------------------------------------------------- S08
    [Fact]
    public async Task S08_InvalidLogin_Fails_WithGenericMessage()
    {
        var email = NewEmail("invalid");
        await factory.CreateUserAsync(email);
        var client = factory.CreateBrowserClient();

        var wrongPassword = await client.LoginAsync(email, "Wrong#Pass123");
        var unknownEmail = await client.LoginAsync(NewEmail("nobody"), "Wrong#Pass123");

        foreach (var response in new[] { wrongPassword, unknownEmail })
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(response.Headers.TryGetValues("Set-Cookie", out var cookies) &&
                         cookies.Any(c => c.StartsWith("CampusIdentity.Auth=") && !c.Contains("expires=Thu, 01 Jan 1970")));
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Email немесе құпия сөз қате", html);
        }

        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Dashboard")).StatusCode);
    }

    [Fact]
    public async Task S08_FiveFailedLogins_LockTheAccount()
    {
        var email = NewEmail("lockout");
        await factory.CreateUserAsync(email);
        var client = factory.CreateBrowserClient();

        for (var i = 0; i < 5; i++)
        {
            await client.LoginAsync(email, "Wrong#Pass123");
        }

        var correctPasswordAfterLockout = await client.LoginAsync(email, CampusAppFactory.StudentPassword);
        Assert.Equal(HttpStatusCode.OK, correctPasswordAfterLockout.StatusCode); // жалпы қате, кіру жоқ
        var lockedOut = await factory.WithUserManagerAsync(async users => await users.IsLockedOutAsync((await users.FindByEmailAsync(email))!));
        Assert.True(lockedOut);
    }

    // ---------------------------------------------------------------- S15
    [Fact]
    public async Task S15_Logout_ViaGet_IsNotAllowed_AndSessionRemains()
    {
        var email = NewEmail("logoutget");
        await factory.CreateUserAsync(email);
        var client = factory.CreateBrowserClient();
        await client.LoginSuccessfullyAsync(email, CampusAppFactory.StudentPassword);

        var response = await client.GetAsync("/Account/Logout");

        // Logout тек [HttpPost]: conventional routing GET үшін әрекет таппайды (404), 405 те қабылданады.
        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Dashboard")).StatusCode);
    }

    [Fact]
    public async Task S15_Logout_ViaPost_WithToken_SignsOut()
    {
        var email = NewEmail("logoutpost");
        await factory.CreateUserAsync(email);
        var client = factory.CreateBrowserClient();
        await client.LoginSuccessfullyAsync(email, CampusAppFactory.StudentPassword);
        var token = await client.GetAntiforgeryTokenAsync("/Dashboard");

        var response = await client.PostFormAsync("/Account/Logout", [new("__RequestVerificationToken", token)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.LocationPath());
        var dashboard = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, dashboard.StatusCode);
        Assert.StartsWith("/Account/Login", dashboard.LocationPath());
    }
}

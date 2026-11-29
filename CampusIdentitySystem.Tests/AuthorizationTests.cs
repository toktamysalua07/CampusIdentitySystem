using System.Net;
using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Tests.Infrastructure;

namespace CampusIdentitySystem.Tests;

/// <summary>Student және Admin рұқсаттары, жою және antiforgery сценарийлері (S09–S14).</summary>
public class AuthorizationTests(CampusAppFactory factory) : IClassFixture<CampusAppFactory>
{
    private static string NewEmail(string prefix) => $"{prefix}.{Guid.NewGuid():N}@campus.example";

    private async Task<HttpClient> StudentClientAsync()
    {
        var email = NewEmail("student");
        await factory.CreateUserAsync(email, firstName: "Ерлан", lastName: "Жақсыбеков");
        var client = factory.CreateBrowserClient();
        await client.LoginSuccessfullyAsync(email, CampusAppFactory.StudentPassword);
        return client;
    }

    private async Task<HttpClient> AdminClientAsync()
    {
        var client = factory.CreateBrowserClient();
        await client.LoginSuccessfullyAsync(CampusAppFactory.AdminEmail, CampusAppFactory.AdminPassword);
        return client;
    }

    private Task<bool> UserExistsAsync(string id) =>
        factory.WithUserManagerAsync(async users => await users.FindByIdAsync(id) is not null);

    // ---------------------------------------------------------------- S09
    [Fact]
    public async Task S09_Student_CanAccessStudentsDirectory()
    {
        var target = await factory.CreateUserAsync(NewEmail("listed"), firstName: "Мадина", lastName: "Оразова");
        var client = await StudentClientAsync();

        var response = await client.GetAsync("/Students?search=Мадина");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains(target.FullName, html);
        Assert.DoesNotContain(target.Email!, html); // студентке басқалардың email-і көрсетілмейді
    }

    // ---------------------------------------------------------------- S10
    [Fact]
    public async Task S10_Student_DoesNotSeeDeleteControls()
    {
        await factory.CreateUserAsync(NewEmail("visible"));
        var client = await StudentClientAsync();

        var html = await (await client.GetAsync("/Students")).Content.ReadAsStringAsync();

        Assert.DoesNotContain("/Students/Delete", html);
        Assert.DoesNotContain("data-testid=\"delete-student\"", html);
    }

    // ---------------------------------------------------------------- S11
    [Fact]
    public async Task S11_Student_CannotDeleteViaDirectPost_EvenWithValidAntiforgeryToken()
    {
        var target = await factory.CreateUserAsync(NewEmail("victim"));
        var client = await StudentClientAsync();
        var token = await client.GetAntiforgeryTokenAsync("/Students"); // жарамды токен (Logout формасынан)

        var response = await client.PostFormAsync($"/Students/Delete/{target.Id}", [new("__RequestVerificationToken", token)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", response.LocationPath());
        Assert.True(await UserExistsAsync(target.Id)); // дерекқорда қалды
    }

    [Fact]
    public async Task S11_Student_CannotOpenAdminDashboard()
    {
        var client = await StudentClientAsync();

        var response = await client.GetAsync("/Admin");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", response.LocationPath());
        var denied = await client.GetAsync(response.LocationPath());
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    // ---------------------------------------------------------------- S12
    [Fact]
    public async Task S12_Admin_CanViewAndDeleteStudent()
    {
        var target = await factory.CreateUserAsync(NewEmail("deleteme"), firstName: "Асель", lastName: "Төлеуова");
        var client = await AdminClientAsync();

        var page = await client.GetAsync("/Students?search=Асель");
        var html = await page.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains($"/Students/Delete/{target.Id}", html);
        Assert.Contains(target.Email!, html);

        var token = await client.GetAntiforgeryTokenAsync("/Students");
        var response = await client.PostFormAsync($"/Students/Delete/{target.Id}", [new("__RequestVerificationToken", token)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Students", response.LocationPath());
        Assert.False(await UserExistsAsync(target.Id)); // дерекқордан жойылды
    }

    // ---------------------------------------------------------------- S13
    [Fact]
    public async Task S13_Admin_CannotDeleteAnotherAdmin()
    {
        var otherAdmin = await factory.CreateUserAsync(NewEmail("admin2"), RoleNames.Admin, "Second", "Admin");
        var client = await AdminClientAsync();
        var token = await client.GetAntiforgeryTokenAsync("/Students");

        var response = await client.PostFormAsync($"/Students/Delete/{otherAdmin.Id}", [new("__RequestVerificationToken", token)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True(await UserExistsAsync(otherAdmin.Id));
    }

    [Fact]
    public async Task S13_Admin_CannotDeleteSelf()
    {
        var adminId = await factory.WithUserManagerAsync(async users => (await users.FindByEmailAsync(CampusAppFactory.AdminEmail))!.Id);
        var client = await AdminClientAsync();
        var token = await client.GetAntiforgeryTokenAsync("/Students");

        var response = await client.PostFormAsync($"/Students/Delete/{adminId}", [new("__RequestVerificationToken", token)]);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True(await UserExistsAsync(adminId));
    }

    // ---------------------------------------------------------------- S14
    [Fact]
    public async Task S14_AdminDeletePost_WithoutAntiforgeryToken_IsRejected()
    {
        var target = await factory.CreateUserAsync(NewEmail("csrf"));
        var client = await AdminClientAsync();

        var response = await client.PostFormAsync($"/Students/Delete/{target.Id}", []);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(await UserExistsAsync(target.Id));
    }

    [Fact]
    public async Task S14_LogoutPost_WithoutAntiforgeryToken_IsRejected()
    {
        var client = await StudentClientAsync();

        var response = await client.PostFormAsync("/Account/Logout", []);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Dashboard")).StatusCode); // сессия сақталды
    }

    [Theory]
    [InlineData("/Account/Register")]
    [InlineData("/Account/Login")]
    public async Task S14_AnonymousFormPost_WithoutAntiforgeryToken_IsRejected(string url)
    {
        var client = factory.CreateBrowserClient();

        var response = await client.PostFormAsync(url,
        [
            new("Email", NewEmail("nocsrf")), new("Password", CampusAppFactory.StudentPassword),
            new("ConfirmPassword", CampusAppFactory.StudentPassword), new("FirstName", "Test"), new("LastName", "User")
        ]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

using System.Net;
using System.Text.RegularExpressions;
using CampusIdentitySystem.Tests.Infrastructure;

namespace CampusIdentitySystem.Tests;

/// <summary>
/// Негізгі беттер үш тілде көрсетіледі және ешбір ресурс кілті (мысалы "Students_Heading")
/// аударылмай қалмайды. Бұрынғы жобалардағы "орысша мәзір + ағылшынша кесте" қатесінен қорғайды.
/// </summary>
public partial class LocalizationTests(CampusAppFactory factory) : IClassFixture<CampusAppFactory>
{
    // Табылмаған кілт IStringLocalizer арқылы кілттің өзі болып шығады: "Prefix_Name".
    [GeneratedRegex(@"\b(?:Nav|Home|Register|Login|Dashboard|Admin|Students|Table|Profile|Denied|Error|NotFound|Status|Field|Validation|Role|Theme|Toolbar|Common|Js|Rule|Sort|Pagination|Permission|Placeholder|Toast|Matrix|Brand|Footer|Meta|Identity)_[A-Z][A-Za-z0-9]*\b")]
    private static partial Regex LeakedKey();

    public static TheoryData<string, string, string> Cultures => new()
    {
        { "kk-KZ", "kk", "Студенттер тізімі" },
        { "ru-RU", "ru", "Список студентов" },
        { "en-US", "en", "Students Directory" }
    };

    private static readonly string[] AnonymousPages = ["/", "/Account/Login", "/Account/Register", "/does-not-exist"];
    private static readonly string[] AdminPages = ["/Dashboard", "/Students", "/Profile", "/Admin", "/Account/AccessDenied"];

    private async Task<HttpClient> ClientWithCultureAsync(string culture)
    {
        var client = factory.CreateBrowserClient();
        var token = await client.GetAntiforgeryTokenAsync("/");
        var response = await client.PostFormAsync("/Home/SetLanguage",
            [new("__RequestVerificationToken", token), new("culture", culture), new("returnUrl", "/")]);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public async Task MainPages_AreFullyLocalized(string culture, string htmlLang, string directoryTitle)
    {
        var client = await ClientWithCultureAsync(culture);

        foreach (var url in AnonymousPages)
        {
            await AssertLocalizedAsync(client, url, htmlLang);
        }

        await client.LoginSuccessfullyAsync(CampusAppFactory.AdminEmail, CampusAppFactory.AdminPassword);
        foreach (var url in AdminPages)
        {
            await AssertLocalizedAsync(client, url, htmlLang);
        }

        var students = await (await client.GetAsync("/Students")).Content.ReadAsStringAsync();
        Assert.Contains(directoryTitle, students);
    }

    [Fact]
    public async Task DefaultLanguage_IsKazakh()
    {
        var client = factory.CreateBrowserClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

        var html = await (await client.GetAsync("/")).Content.ReadAsStringAsync();

        Assert.Contains("<html lang=\"kk\"", html);
        Assert.Contains("Басты бет", html);
    }

    [Fact]
    public async Task ValidationMessages_AreLocalized_InRussian()
    {
        var client = await ClientWithCultureAsync("ru-RU");

        var response = await client.RegisterAsync("", "", "", "", "");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("обязательно для заполнения", html);
        Assert.DoesNotContain("field is required", html);
    }

    private static async Task AssertLocalizedAsync(HttpClient client, string url, string htmlLang)
    {
        var response = await client.GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound or HttpStatusCode.Forbidden,
            $"{url} returned {(int)response.StatusCode}");
        Assert.Contains($"<html lang=\"{htmlLang}\"", html);
        var leaked = LeakedKey().Matches(html).Select(m => m.Value).Distinct().ToList();
        Assert.True(leaked.Count == 0, $"{url} ({htmlLang}) has untranslated keys: {string.Join(", ", leaked)}");
    }
}

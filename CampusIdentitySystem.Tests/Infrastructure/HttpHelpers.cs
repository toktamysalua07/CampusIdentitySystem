using System.Net;
using System.Text.RegularExpressions;

namespace CampusIdentitySystem.Tests.Infrastructure;

public static partial class HttpHelpers
{
    [GeneratedRegex("<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();

    /// <summary>Бетті ашып, ондағы формадан нақты antiforgery токенін алады.</summary>
    public static async Task<string> GetAntiforgeryTokenAsync(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var match = TokenRegex().Match(html);
        Assert.True(match.Success, $"No antiforgery token found on {url}");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    public static Task<HttpResponseMessage> PostFormAsync(this HttpClient client, string url, IEnumerable<KeyValuePair<string, string>> fields) =>
        client.PostAsync(url, new FormUrlEncodedContent(fields));

    public static async Task<HttpResponseMessage> RegisterAsync(this HttpClient client, string email,
        string password = CampusAppFactory.StudentPassword, string? confirm = null,
        string firstName = "Айгерім", string lastName = "Сәрсенова",
        IEnumerable<KeyValuePair<string, string>>? extraFields = null)
    {
        var token = await client.GetAntiforgeryTokenAsync("/Account/Register");
        var fields = new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", token),
            new("FirstName", firstName),
            new("LastName", lastName),
            new("Email", email),
            new("Password", password),
            new("ConfirmPassword", confirm ?? password)
        };
        if (extraFields is not null)
        {
            fields.AddRange(extraFields);
        }

        return await client.PostFormAsync("/Account/Register", fields);
    }

    public static async Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password, string? returnUrl = null)
    {
        var url = returnUrl is null ? "/Account/Login" : $"/Account/Login?returnUrl={Uri.EscapeDataString(returnUrl)}";
        var token = await client.GetAntiforgeryTokenAsync(url);
        return await client.PostFormAsync(url,
        [
            new("__RequestVerificationToken", token),
            new("Email", email),
            new("Password", password),
            new("RememberMe", "false")
        ]);
    }

    public static async Task LoginSuccessfullyAsync(this HttpClient client, string email, string password)
    {
        var response = await client.LoginAsync(email, password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Dashboard", response.Headers.Location?.OriginalString);
    }

    public static string? LocationPath(this HttpResponseMessage response)
    {
        var location = response.Headers.Location;
        if (location is null)
        {
            return null;
        }

        return location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
    }
}

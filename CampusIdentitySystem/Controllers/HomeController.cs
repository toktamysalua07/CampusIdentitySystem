using System.Diagnostics;
using CampusIdentitySystem.Localization;
using CampusIdentitySystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace CampusIdentitySystem.Controllers;

[AllowAnonymous]
public class HomeController(ILogger<HomeController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    /// <summary>Тіл таңдау: cookie-ге жазып, тек жергілікті бетке қайтарады.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetLanguage(string culture, string? returnUrl)
    {
        if (!CultureSettings.IsSupported(culture))
        {
            culture = CultureSettings.DefaultCulture;
        }

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax
            });

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    /// <summary>500 — өңделмеген қате. Production-да stack trace көрсетілмейді.</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (feature is not null)
        {
            logger.LogError(feature.Error, "Unhandled exception on {Path}", feature.Path);
        }

        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            StatusCode = StatusCodes.Status500InternalServerError
        });
    }

    /// <summary>404 және басқа HTTP қате кодтарына арналған бет.</summary>
    [ActionName("StatusCode")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusCodePage(int code)
    {
        var statusCode = code is >= 400 and <= 599 ? code : StatusCodes.Status404NotFound;
        Response.StatusCode = statusCode;
        return View("StatusCode", new ErrorViewModel { StatusCode = statusCode });
    }
}

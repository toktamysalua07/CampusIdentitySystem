using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Data;
using CampusIdentitySystem.Localization;
using CampusIdentitySystem.Models;
using CampusIdentitySystem.Services;
using CampusIdentitySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CampusIdentitySystem.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    AppDbContext db,
    IStringLocalizer<SharedResource> localizer,
    ILogger<AccountController> logger) : Controller
{
    // ------------------------------------------------------------------ Register

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (IsSignedIn())
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (IsSignedIn())
        {
            return RedirectToAction("Index", "Dashboard");
        }

        if (!ModelState.IsValid)
        {
            var invalidFields = ModelState.Where(entry => entry.Value?.Errors.Count > 0).Select(entry => entry.Key);
            logger.LogInformation("Registration rejected by ModelState. Invalid fields: {Fields}", string.Join(", ", invalidFields));
            return View(model);
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        // CreateAsync пен AddToRoleAsync бір DbContext-ті қолданады, сондықтан екеуі бір EF Core транзакциясында
        // орындалады: тек екеуі де сәтті болса ғана Commit жасалады. Компенсациялық DeleteAsync қажет емес.
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var createResult = await userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                logger.LogInformation("Registration rejected by Identity: {ErrorCodes}", ErrorCodes(createResult));
                if (!await TryRollbackAsync(transaction))
                {
                    ModelState.AddModelError(string.Empty, localizer["Register_Failed"]);
                    return View(model);
                }

                AddIdentityErrors(createResult);
                return View(model);
            }

            // Рөл ТЕК серверде тағайындалады — формадан ешқандай Role мәні қабылданбайды.
            var roleResult = await userManager.AddToRoleAsync(user, RoleNames.Student);
            if (!roleResult.Succeeded)
            {
                var rolledBack = await TryRollbackAsync(transaction);
                logger.LogError("Student role assignment failed: {ErrorCodes}. Transaction rollback succeeded: {RolledBack}",
                    ErrorCodes(roleResult), rolledBack);
                // Rollback сәтсіз болса, «тіркелу тоқтатылды» деп мәлімдемейміз — тек жалпы қауіпсіз хабарлама.
                ModelState.AddModelError(string.Empty, localizer[rolledBack ? "Register_RoleFailed" : "Register_Failed"]);
                return View(model);
            }

            await transaction.CommitAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Дерекқор немесе Identity ерекше жағдайы (мысалы, DbUpdateException, рөл жоқ болса InvalidOperationException).
            var rolledBack = await TryRollbackAsync(transaction);
            logger.LogError(exception, "Registration failed with an exception. Transaction rollback succeeded: {RolledBack}", rolledBack);
            ModelState.AddModelError(string.Empty, localizer["Register_Failed"]);
            return View(model);
        }

        logger.LogInformation("User {UserId} registered and assigned role {Role}.", user.Id, RoleNames.Student);

        // Тек Commit сәтті болғаннан кейін ғана жүйеге кіргіземіз — жартылай тіркелген аккаунт ешқашан кірмейді.
        await signInManager.SignInAsync(user, isPersistent: false);
        TempData.ToastSuccess(localizer["Toast_RegisterSuccess", user.FirstName]);
        return RedirectToAction("Index", "Dashboard");
    }

    // ------------------------------------------------------------------ Login

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (IsSignedIn())
        {
            return RedirectToAction("Index", "Dashboard");
        }

        ViewData["ReturnUrl"] = SafeReturnUrl(returnUrl);
        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        returnUrl = SafeReturnUrl(returnUrl);
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            logger.LogInformation("User signed in successfully.");
            var user = await userManager.FindByEmailAsync(model.Email.Trim());
            TempData.ToastSuccess(localizer["Toast_LoginSuccess", user?.FirstName ?? string.Empty]);
            return returnUrl is not null ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Dashboard");
        }

        if (result.IsLockedOut)
        {
            logger.LogWarning("Sign-in rejected: account is locked out.");
        }
        else
        {
            logger.LogInformation("Sign-in failed: invalid credentials or sign-in not allowed.");
        }

        // Бір жалпы хабарлама: email бар-жоғы немесе бұғаттау туралы ақпарат ашылмайды.
        ModelState.AddModelError(string.Empty, localizer["Login_Failed"]);
        model.Password = string.Empty;
        return View(model);
    }

    // ------------------------------------------------------------------ Logout

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        logger.LogInformation("User signed out.");
        TempData.ToastSuccess(localizer["Toast_LogoutSuccess"]);
        return RedirectToAction("Index", "Home");
    }

    // ------------------------------------------------------------------ Access denied

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied(string? returnUrl = null)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["DeniedPath"] = SafeReturnUrl(returnUrl);
        return View();
    }

    // ------------------------------------------------------------------ Helpers

    private bool IsSignedIn() => signInManager.IsSignedIn(User);

    private static string ErrorCodes(IdentityResult result) =>
        string.Join(", ", result.Errors.Select(error => error.Code));

    /// <summary>
    /// Транзакцияны кері қайтарады және нәтижесін шынайы қайтарады: rollback сәтсіз болса, false
    /// қайтарылып, журналға Critical деңгейде жазылады (құпия мәндерсіз).
    /// </summary>
    private async Task<bool> TryRollbackAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear(); // сәтсіз пайдаланушы нысаны контексте қалмауы үшін
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogCritical(exception, "Registration transaction rollback failed. The database must be checked for an incomplete account.");
            return false;
        }
    }

    private string? SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : null;

    private void AddIdentityErrors(IdentityResult result)
    {
        var codes = result.Errors.Select(error => error.Code).ToHashSet();

        foreach (var error in result.Errors)
        {
            // UserName = Email болғандықтан, DuplicateUserName хабарламасы DuplicateEmail-ді қайталайды.
            if (error.Code == nameof(IdentityErrorDescriber.DuplicateUserName) &&
                codes.Contains(nameof(IdentityErrorDescriber.DuplicateEmail)))
            {
                continue;
            }

            var field = error.Code switch
            {
                _ when error.Code.StartsWith("Password", StringComparison.Ordinal) => nameof(RegisterViewModel.Password),
                nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.InvalidEmail)
                    or nameof(IdentityErrorDescriber.DuplicateUserName) or nameof(IdentityErrorDescriber.InvalidUserName)
                    => nameof(RegisterViewModel.Email),
                _ => string.Empty
            };

            ModelState.AddModelError(field, error.Description);
        }
    }
}

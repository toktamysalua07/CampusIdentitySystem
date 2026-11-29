using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Localization;
using CampusIdentitySystem.Models;
using CampusIdentitySystem.Services;
using CampusIdentitySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace CampusIdentitySystem.Controllers;

[Authorize]
public class ProfileController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IStringLocalizer<SharedResource> localizer,
    ILogger<ProfileController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        return View(await BuildModelAsync(user, new EditProfileViewModel { FirstName = user.FirstName, LastName = user.LastName }));
    }

    /// <summary>
    /// Тек аты мен тегі өзгереді. EditProfileViewModel-де Email/Role өрістері жоқ,
    /// сондықтан рөлді профиль арқылы өзгерту мүмкін емес.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update([Bind(Prefix = nameof(ProfileViewModel.Edit))] EditProfileViewModel edit)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        if (!ModelState.IsValid)
        {
            return View(nameof(Index), await BuildModelAsync(user, edit));
        }

        user.FirstName = edit.FirstName.Trim();
        user.LastName = edit.LastName.Trim();

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            logger.LogError("Profile update failed for {UserId}: {ErrorCodes}", user.Id,
                string.Join(", ", result.Errors.Select(error => error.Code)));
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(nameof(Index), await BuildModelAsync(user, edit));
        }

        // Навигациядағы аты-жөн жаңаруы үшін cookie қайта шығарылады.
        await signInManager.RefreshSignInAsync(user);
        logger.LogInformation("Profile updated for {UserId}.", user.Id);
        TempData.ToastSuccess(localizer["Toast_ProfileUpdated"]);
        return RedirectToAction(nameof(Index));
    }

    private async Task<ProfileViewModel> BuildModelAsync(ApplicationUser user, EditProfileViewModel edit) => new()
    {
        FirstName = user.FirstName,
        LastName = user.LastName,
        Email = user.Email ?? string.Empty,
        Role = await userManager.IsInRoleAsync(user, RoleNames.Admin) ? RoleNames.Admin : RoleNames.Student,
        CreatedAt = user.CreatedAt,
        Edit = edit
    };
}

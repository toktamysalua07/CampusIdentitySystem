using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Data;
using CampusIdentitySystem.Models;
using CampusIdentitySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusIdentitySystem.Controllers;

/// <summary>Жеке басқару тақтасы: Student және Admin рөлдеріне қолжетімді, қонаққа — жоқ.</summary>
[Authorize]
public class DashboardController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            // Cookie бар, бірақ аккаунт жойылған — сессияны тоқтатамыз.
            await signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        var isAdmin = await userManager.IsInRoleAsync(user, RoleNames.Admin);

        var model = new DashboardViewModel
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email ?? string.Empty,
            Role = isAdmin ? RoleNames.Admin : RoleNames.Student,
            IsAdmin = isAdmin,
            CreatedAt = user.CreatedAt,
            TotalStudents = await db.CountUsersInRoleAsync(RoleNames.Student)
        };

        return View(model);
    }
}

using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Data;
using CampusIdentitySystem.Localization;
using CampusIdentitySystem.Models;
using CampusIdentitySystem.Services;
using CampusIdentitySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using System.Globalization;

namespace CampusIdentitySystem.Controllers;

/// <summary>
/// Студенттер каталогы. Тізімді кез келген кірген пайдаланушы (Student, Admin) көре алады,
/// ал жою әрекеті тек Admin рөліне рұқсат етілген.
/// </summary>
[Authorize]
public class StudentsController(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    IStringLocalizer<SharedResource> localizer,
    ILogger<StudentsController> logger) : Controller
{
    public const int PageSize = 6;
    private const int MaxSearchLength = 100;

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? sort, int page = 1)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        sort = sort is not null && StudentDirectoryViewModel.SortOptions.Contains(sort) ? sort : StudentDirectoryViewModel.SortNameAsc;
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > MaxSearchLength)
        {
            search = search[..MaxSearchLength];
        }

        // Тек Student рөліндегі пайдаланушылар, тек қажетті бағандар (PasswordHash т.б. алынбайды).
        var students = await db.Users
            .AsNoTracking()
            .Where(user => db.UserRoles.Any(userRole => userRole.UserId == user.Id &&
                db.Roles.Any(role => role.Id == userRole.RoleId && role.Name == RoleNames.Student)))
            .Select(user => new StudentViewModel
            {
                Id = isAdmin ? user.Id : null,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = isAdmin ? user.Email : null,
                CreatedAt = user.CreatedAt
            })
            .ToListAsync();

        var totalStudents = students.Count;

        // SQLite LIKE/NOCASE тек ASCII әріптерін салыстырады, ал аты-жөндер қазақ/орыс әріптерімен жазылады.
        // Сондықтан іздеу мен сұрыптау ағымдағы мәдениет ережелерімен (регистрге тәуелсіз) орындалады.
        var culture = CultureInfo.CurrentCulture;
        IEnumerable<StudentViewModel> query = students;
        if (search is not null)
        {
            query = query.Where(student =>
                culture.CompareInfo.IndexOf(student.FullName, search, CompareOptions.IgnoreCase) >= 0 ||
                (isAdmin && student.Email is not null &&
                 student.Email.Contains(search, StringComparison.OrdinalIgnoreCase)));
        }

        var comparer = StringComparer.Create(culture, ignoreCase: true);
        query = sort switch
        {
            StudentDirectoryViewModel.SortNameDesc => query.OrderByDescending(s => s.FirstName, comparer).ThenByDescending(s => s.LastName, comparer),
            StudentDirectoryViewModel.SortNewest => query.OrderByDescending(s => s.CreatedAt),
            StudentDirectoryViewModel.SortOldest => query.OrderBy(s => s.CreatedAt),
            _ => query.OrderBy(s => s.FirstName, comparer).ThenBy(s => s.LastName, comparer)
        };

        var filtered = query.ToList();
        var totalPages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var model = new StudentDirectoryViewModel
        {
            Students = filtered.Skip((page - 1) * PageSize).Take(PageSize).ToList(),
            Search = search,
            Sort = sort,
            Page = page,
            PageSize = PageSize,
            TotalPages = totalPages,
            FilteredCount = filtered.Count,
            TotalStudents = totalStudents,
            IsAdmin = isAdmin
        };

        return View(model);
    }

    /// <summary>
    /// Студентті жою. Батырманы жасыру жеткіліксіз — сондықтан рұқсат серверде тексеріледі:
    /// [Authorize(Roles = "Admin")] Student сұранысын 403/AccessDenied-ке бұрады.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, string? search, string? sort, int page = 1)
    {
        var backToList = RedirectToAction(nameof(Index), new { search, sort, page });
        var currentUserId = userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(id))
        {
            TempData.ToastError(localizer["Students_DeleteNotFound"]);
            return backToList;
        }

        if (id == currentUserId)
        {
            logger.LogWarning("Admin {AdminId} attempted to delete their own account via the student endpoint.", currentUserId);
            TempData.ToastError(localizer["Students_DeleteSelf"]);
            return backToList;
        }

        var target = await userManager.FindByIdAsync(id);
        if (target is null)
        {
            TempData.ToastError(localizer["Students_DeleteNotFound"]);
            return backToList;
        }

        // Мақсатты аккаунттың рөлі серверде тексеріледі: Admin-ді бұл endpoint арқылы жоюға болмайды.
        if (await userManager.IsInRoleAsync(target, RoleNames.Admin))
        {
            logger.LogWarning("Admin {AdminId} attempted to delete administrator {TargetId}. Request rejected.", currentUserId, target.Id);
            TempData.ToastError(localizer["Students_DeleteAdmin"]);
            return backToList;
        }

        if (!await userManager.IsInRoleAsync(target, RoleNames.Student))
        {
            TempData.ToastError(localizer["Students_DeleteNotStudent"]);
            return backToList;
        }

        var result = await userManager.DeleteAsync(target);
        if (!result.Succeeded)
        {
            logger.LogError("Deleting student {TargetId} failed: {ErrorCodes}", target.Id,
                string.Join(", ", result.Errors.Select(error => error.Code)));
            TempData.ToastError(localizer["Students_DeleteFailed"]);
            return backToList;
        }

        logger.LogInformation("Admin {AdminId} deleted student {TargetId}.", currentUserId, target.Id);
        TempData.ToastSuccess(localizer["Students_DeleteSuccess", target.FullName]);
        return backToList;
    }
}

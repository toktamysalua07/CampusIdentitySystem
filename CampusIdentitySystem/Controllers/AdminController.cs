using CampusIdentitySystem.Constants;
using CampusIdentitySystem.Data;
using CampusIdentitySystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusIdentitySystem.Controllers;

/// <summary>Әкімші тақтасы — бүкіл контроллер тек Admin рөліне қолжетімді.</summary>
[Authorize(Roles = RoleNames.Admin)]
public class AdminController(AppDbContext db) : Controller
{
    private const int RecentCount = 5;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var weekAgo = DateTime.UtcNow.AddDays(-7);

        var recent = await db.Users
            .AsNoTracking()
            .OrderByDescending(user => user.CreatedAt)
            .Take(RecentCount)
            .Select(user => new RecentRegistrationViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                CreatedAt = user.CreatedAt,
                Role = db.UserRoles
                    .Where(userRole => userRole.UserId == user.Id)
                    .Join(db.Roles, userRole => userRole.RoleId, role => role.Id, (_, role) => role.Name)
                    .FirstOrDefault()
            })
            .ToListAsync();

        var model = new AdminDashboardViewModel
        {
            TotalUsers = await db.Users.CountAsync(),
            TotalStudents = await db.CountUsersInRoleAsync(RoleNames.Student),
            TotalAdmins = await db.CountUsersInRoleAsync(RoleNames.Admin),
            NewStudentsLast7Days = await db.Users.CountAsync(user => user.CreatedAt >= weekAgo &&
                db.UserRoles.Any(userRole => userRole.UserId == user.Id &&
                    db.Roles.Any(role => role.Id == userRole.RoleId && role.Name == RoleNames.Student))),
            RecentRegistrations = recent
        };

        return View(model);
    }
}

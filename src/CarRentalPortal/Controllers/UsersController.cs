using CarRentalPortal.Data;
using CarRentalPortal.Models;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly UserManager<AppUser> _users;
    private readonly RoleManager<IdentityRole<int>> _roles;

    public UsersController(UserManager<AppUser> users, RoleManager<IdentityRole<int>> roles)
    {
        _users = users;
        _roles = roles;
    }

    public async Task<IActionResult> Index()
    {
        var accounts = await _users.Users.AsNoTracking().OrderBy(u => u.UserName).ToListAsync();
        var list = new List<UserRoleViewModel>();
        foreach (var u in accounts)
        {
            list.Add(new UserRoleViewModel
            {
                UserId = u.Id,
                Username = u.UserName ?? string.Empty,
                FullName = u.FullName,
                Email = u.Email,
                IsActive = u.IsActive,
                Roles = (await _users.GetRolesAsync(u)).ToList()
            });
        }

        var availableRoles = await _roles.Roles.AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => r.Name!)
            .ToListAsync();

        return View(new UserRoleListViewModel
        {
            Users = list,
            AvailableRoles = availableRoles,
            Message = TempData["Message"] as string
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleRole(int userId, string role)
    {
        if (string.IsNullOrWhiteSpace(role) || !await _roles.RoleExistsAsync(role))
        {
            TempData["Message"] = "Rol bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _users.FindByIdAsync(userId.ToString());
        if (user is null) return NotFound();

        if (await _users.IsInRoleAsync(user, role))
        {
            if (user.UserName == DataSeeder.AdminUsername && role == DataSeeder.AdminRole)
            {
                TempData["Message"] = "Ana yönetici hesabından Admin rolü kaldırılamaz.";
                return RedirectToAction(nameof(Index));
            }
            await _users.RemoveFromRoleAsync(user, role);
            TempData["Message"] = $"{user.UserName} kullanıcısından '{role}' rolü kaldırıldı.";
        }
        else
        {
            await _users.AddToRoleAsync(user, role);
            TempData["Message"] = $"{user.UserName} kullanıcısına '{role}' rolü verildi.";
        }

        // Rol değişikliği mevcut oturum çerezinde 1 dakika içinde geçerli olsun (SecurityStampValidator).
        await _users.UpdateSecurityStampAsync(user);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int userId)
    {
        var user = await _users.FindByIdAsync(userId.ToString());
        if (user is null) return NotFound();

        if (user.UserName == DataSeeder.AdminUsername)
        {
            TempData["Message"] = "Ana yönetici hesabı devre dışı bırakılamaz.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = !user.IsActive;
        await _users.UpdateAsync(user);
        // Devre dışı bırakılan kullanıcının açık oturumu en geç 1 dakikada düşer.
        await _users.UpdateSecurityStampAsync(user);
        TempData["Message"] = $"{user.UserName} hesabı {(user.IsActive ? "etkinleştirildi" : "devre dışı bırakıldı")}.";
        return RedirectToAction(nameof(Index));
    }
}

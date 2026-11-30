using CarRentalPortal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize]
public class DatabaseController : Controller
{
    private readonly DatabaseInfoService _dbInfo;

    public DatabaseController(DatabaseInfoService dbInfo) => _dbInfo = dbInfo;

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Veritabanı";
        return View(await _dbInfo.GetOverviewAsync());
    }

    public async Task<IActionResult> Table(string name)
    {
        var table = await _dbInfo.GetTableAsync(name ?? "");
        if (table is null)
        {
            TempData["Error"] = $"Tablo bulunamadı: {name}";
            return RedirectToAction(nameof(Index));
        }

        ViewData["Title"] = "Veritabanı · " + table.Name;
        return View(table);
    }
}

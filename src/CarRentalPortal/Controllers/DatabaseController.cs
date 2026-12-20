using CarRentalPortal.Services;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize(Roles = "Admin")]
public class DatabaseController : Controller
{
    private readonly DatabaseInfoService _dbInfo;
    private readonly IConfiguration _config;

    public DatabaseController(DatabaseInfoService dbInfo, IConfiguration config)
    {
        _dbInfo = dbInfo;
        _config = config;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Veritabanı";
        if (_config.GetValue<bool>("UseInMemory"))
        {
            // InMemory modunda SQL Server sistem görünümleri yoktur; 500 vermek yerine açıklayıcı sayfa göster.
            return View(new DatabaseOverviewViewModel
            {
                DatabaseName = "InMemory (demo)",
                DataSource = "SQL Server bağlı değil",
                ServerVersion = "Uygulama UseInMemory=true ile çalışıyor.",
                LoginName = "-",
                Notice = "Bu ekran SQL Server'a bağlanınca tabloları, satır sayılarını ve migration geçmişini gösterir. Şu an InMemory demo modundasınız."
            });
        }
        return View(await _dbInfo.GetOverviewAsync());
    }

    public async Task<IActionResult> Table(string name)
    {
        if (_config.GetValue<bool>("UseInMemory"))
        {
            TempData["Error"] = "Tablo gezgini yalnız SQL Server modunda kullanılabilir (şu an InMemory demo).";
            return RedirectToAction(nameof(Index));
        }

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

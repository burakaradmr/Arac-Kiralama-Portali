using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize]
public class BrandsController : Controller
{
    private readonly IBrandRepository _brands;
    private readonly IVehicleRepository _vehicles;

    public BrandsController(IBrandRepository brands, IVehicleRepository vehicles)
    {
        _brands = brands;
        _vehicles = vehicles;
    }

    public async Task<IActionResult> Index() => View(await _brands.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View(new BrandFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BrandFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        await _brands.AddAsync(new Brand { Name = vm.Name.Trim(), Country = vm.Country?.Trim() });
        await _brands.SaveAsync();
        TempData["Success"] = "Marka eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var b = await _brands.GetByIdAsync(id);
        if (b is null) return NotFound();
        return View(new BrandFormViewModel { Id = b.Id, Name = b.Name, Country = b.Country });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(BrandFormViewModel vm)
    {
        var b = await _brands.GetByIdAsync(vm.Id);
        if (b is null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        b.Name = vm.Name.Trim();
        b.Country = vm.Country?.Trim();
        _brands.Update(b);
        await _brands.SaveAsync();
        TempData["Success"] = "Marka güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var b = await _brands.GetByIdAsync(id);
        if (b is null) return NotFound();

        if ((await _vehicles.FindAsync(v => v.BrandId == id)).Any())
        {
            TempData["Error"] = "Bu markaya bağlı araçlar var.";
            return RedirectToAction(nameof(Index));
        }

        _brands.Remove(b);
        await _brands.SaveAsync();
        TempData["Success"] = "Marka silindi.";
        return RedirectToAction(nameof(Index));
    }
}

using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize]
public class CategoriesController : Controller
{
    private readonly ICategoryRepository _categories;
    private readonly IVehicleRepository _vehicles;

    public CategoriesController(ICategoryRepository categories, IVehicleRepository vehicles)
    {
        _categories = categories;
        _vehicles = vehicles;
    }

    public async Task<IActionResult> Index() => View(await _categories.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        await _categories.AddAsync(new Category { Name = vm.Name.Trim(), Description = vm.Description?.Trim() });
        await _categories.SaveAsync();
        TempData["Success"] = "Kategori eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _categories.GetByIdAsync(id);
        if (c is null) return NotFound();
        return View(new CategoryFormViewModel { Id = c.Id, Name = c.Name, Description = c.Description });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CategoryFormViewModel vm)
    {
        var c = await _categories.GetByIdAsync(vm.Id);
        if (c is null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        c.Name = vm.Name.Trim();
        c.Description = vm.Description?.Trim();
        _categories.Update(c);
        await _categories.SaveAsync();
        TempData["Success"] = "Kategori güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _categories.GetByIdAsync(id);
        if (c is null) return NotFound();

        if ((await _vehicles.FindAsync(v => v.CategoryId == id)).Any())
        {
            TempData["Error"] = "Bu kategoriye bağlı araçlar var.";
            return RedirectToAction(nameof(Index));
        }

        _categories.Remove(c);
        await _categories.SaveAsync();
        TempData["Success"] = "Kategori silindi.";
        return RedirectToAction(nameof(Index));
    }
}

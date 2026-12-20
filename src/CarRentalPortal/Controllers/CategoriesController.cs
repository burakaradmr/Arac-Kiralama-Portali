using AutoMapper;
using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Controllers;

[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly CategoryRepository _categories;
    private readonly VehicleRepository _vehicles;
    private readonly IMapper _mapper;

    public CategoriesController(CategoryRepository categories, VehicleRepository vehicles, IMapper mapper)
    {
        _categories = categories;
        _vehicles = vehicles;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index() => View(await _categories.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        vm.Name = vm.Name.Trim();
        vm.Description = vm.Description?.Trim();
        var nameKey = vm.Name.ToLower();
        if (_categories.Where(c => c.Name.ToLower() == nameKey).Any())
            ModelState.AddModelError(nameof(vm.Name), "Bu kategori zaten kayıtlı.");
        if (!ModelState.IsValid) return View(vm);
        var category = _mapper.Map<Category>(vm);
        try { await _categories.AddAsync(category); }
        catch (DbUpdateException) { ModelState.AddModelError(nameof(vm.Name), "Bu kategori zaten kayıtlı."); return View(vm); }
        TempData["Success"] = "Kategori eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _categories.GetByIdAsync(id);
        if (c is null) return NotFound();
        return View(_mapper.Map<CategoryFormViewModel>(c));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CategoryFormViewModel vm)
    {
        var c = await _categories.GetByIdAsync(vm.Id);
        if (c is null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        vm.Name = vm.Name.Trim();
        vm.Description = vm.Description?.Trim();
        var nameKey = vm.Name.ToLower();
        if (_categories.Where(x => x.Name.ToLower() == nameKey && x.Id != vm.Id).Any())
            ModelState.AddModelError(nameof(vm.Name), "Bu kategori zaten kayıtlı.");
        if (!ModelState.IsValid) return View(vm);
        _mapper.Map(vm, c);
        try { await _categories.UpdateAsync(c); }
        catch (DbUpdateException) { ModelState.AddModelError(nameof(vm.Name), "Bu kategori zaten kayıtlı."); return View(vm); }
        TempData["Success"] = "Kategori güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _categories.GetByIdAsync(id);
        if (c is null) return NotFound();

        if (_vehicles.Where(v => v.CategoryId == id).Any())
        {
            TempData["Error"] = "Bu kategoriye bağlı araçlar var.";
            return RedirectToAction(nameof(Index));
        }

        await _categories.DeleteAsync(c.Id);
        TempData["Success"] = "Kategori silindi.";
        return RedirectToAction(nameof(Index));
    }
}

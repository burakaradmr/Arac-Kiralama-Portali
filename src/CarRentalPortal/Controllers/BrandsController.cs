using AutoMapper;
using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Controllers;

[Authorize(Roles = "Admin")]
public class BrandsController : Controller
{
    private readonly BrandRepository _brands;
    private readonly VehicleRepository _vehicles;
    private readonly IMapper _mapper;

    public BrandsController(BrandRepository brands, VehicleRepository vehicles, IMapper mapper)
    {
        _brands = brands;
        _vehicles = vehicles;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index() => View(await _brands.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View(new BrandFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BrandFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        vm.Name = vm.Name.Trim();
        vm.Country = vm.Country?.Trim();
        var nameKey = vm.Name.ToLower();
        if (_brands.Where(b => b.Name.ToLower() == nameKey).Any())
            ModelState.AddModelError(nameof(vm.Name), "Bu marka zaten kayıtlı.");
        if (!ModelState.IsValid) return View(vm);
        var brand = _mapper.Map<Brand>(vm);
        try { await _brands.AddAsync(brand); }
        catch (DbUpdateException) { ModelState.AddModelError(nameof(vm.Name), "Bu marka zaten kayıtlı."); return View(vm); }
        TempData["Success"] = "Marka eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var b = await _brands.GetByIdAsync(id);
        if (b is null) return NotFound();
        return View(_mapper.Map<BrandFormViewModel>(b));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(BrandFormViewModel vm)
    {
        var b = await _brands.GetByIdAsync(vm.Id);
        if (b is null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        vm.Name = vm.Name.Trim();
        vm.Country = vm.Country?.Trim();
        var nameKey = vm.Name.ToLower();
        if (_brands.Where(x => x.Name.ToLower() == nameKey && x.Id != vm.Id).Any())
            ModelState.AddModelError(nameof(vm.Name), "Bu marka zaten kayıtlı.");
        if (!ModelState.IsValid) return View(vm);
        _mapper.Map(vm, b);
        try { await _brands.UpdateAsync(b); }
        catch (DbUpdateException) { ModelState.AddModelError(nameof(vm.Name), "Bu marka zaten kayıtlı."); return View(vm); }
        TempData["Success"] = "Marka güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var b = await _brands.GetByIdAsync(id);
        if (b is null) return NotFound();

        if (_vehicles.Where(v => v.BrandId == id).Any())
        {
            TempData["Error"] = "Bu markaya bağlı araçlar var.";
            return RedirectToAction(nameof(Index));
        }

        await _brands.DeleteAsync(b.Id);
        TempData["Success"] = "Marka silindi.";
        return RedirectToAction(nameof(Index));
    }
}

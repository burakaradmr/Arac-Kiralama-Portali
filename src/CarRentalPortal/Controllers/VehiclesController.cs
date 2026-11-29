using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize]
public class VehiclesController : Controller
{
    private readonly IVehicleRepository _vehicles;
    private readonly IBrandRepository _brands;
    private readonly ICategoryRepository _categories;
    private readonly IRentalRepository _rentals;

    public VehiclesController(IVehicleRepository vehicles, IBrandRepository brands,
        ICategoryRepository categories, IRentalRepository rentals)
    {
        _vehicles = vehicles;
        _brands = brands;
        _categories = categories;
        _rentals = rentals;
    }

    public async Task<IActionResult> Index(string? search, int? brandId, VehicleStatus? status)
    {
        var items = await _vehicles.SearchAsync(search, brandId, status);
        var all = await _vehicles.GetAllAsync();

        var vm = new VehicleListViewModel
        {
            Items = items.Select(v => new VehicleRowViewModel
            {
                Id = v.Id,
                Plate = v.Plate,
                Model = v.Model,
                Year = v.Year,
                DailyPrice = v.DailyPrice,
                Status = v.Status,
                StatusText = v.StatusText,
                Brand = v.Brand?.Name ?? "-",
                Category = v.Category?.Name ?? "-",
                ImageUrl = v.ImageUrl,
                RentalCount = v.Rentals?.Count ?? 0
            }).ToList(),
            Brands = await _brands.GetAllAsync(),
            Categories = await _categories.GetAllAsync(),
            Search = search,
            BrandId = brandId,
            Status = status,
            TotalCount = all.Count,
            AvailableCount = all.Count(v => v.Status == VehicleStatus.Available)
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new VehicleFormViewModel
        {
            Brands = await _brands.GetAllAsync(),
            Categories = await _categories.GetAllAsync()
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VehicleFormViewModel vm)
    {
        if (await _vehicles.FindAsync(v => v.Plate == vm.Plate.Trim()).ContinueWith(t => t.Result.Any()))
            ModelState.AddModelError(nameof(vm.Plate), "Bu plaka zaten kayıtlı.");

        if (!ModelState.IsValid)
        {
            vm.Brands = await _brands.GetAllAsync();
            vm.Categories = await _categories.GetAllAsync();
            return View(vm);
        }

        var vehicle = new Vehicle
        {
            Plate = vm.Plate.Trim().ToUpperInvariant(),
            Model = vm.Model.Trim(),
            Year = vm.Year,
            DailyPrice = vm.DailyPrice,
            Status = vm.Status,
            ImageUrl = vm.ImageUrl,
            BrandId = vm.BrandId,
            CategoryId = vm.CategoryId
        };

        await _vehicles.AddAsync(vehicle);
        await _vehicles.SaveAsync();
        TempData["Success"] = "Araç eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var v = await _vehicles.GetByIdAsync(id);
        if (v is null) return NotFound();

        return View(new VehicleFormViewModel
        {
            Id = v.Id,
            Plate = v.Plate,
            Model = v.Model,
            Year = v.Year,
            DailyPrice = v.DailyPrice,
            Status = v.Status,
            ImageUrl = v.ImageUrl,
            BrandId = v.BrandId,
            CategoryId = v.CategoryId,
            Brands = await _brands.GetAllAsync(),
            Categories = await _categories.GetAllAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(VehicleFormViewModel vm)
    {
        var v = await _vehicles.GetByIdAsync(vm.Id);
        if (v is null) return NotFound();

        if (!ModelState.IsValid)
        {
            vm.Brands = await _brands.GetAllAsync();
            vm.Categories = await _categories.GetAllAsync();
            return View(vm);
        }

        v.Plate = vm.Plate.Trim().ToUpperInvariant();
        v.Model = vm.Model.Trim();
        v.Year = vm.Year;
        v.DailyPrice = vm.DailyPrice;
        v.Status = vm.Status;
        v.ImageUrl = vm.ImageUrl;
        v.BrandId = vm.BrandId;
        v.CategoryId = vm.CategoryId;

        _vehicles.Update(v);
        await _vehicles.SaveAsync();
        TempData["Success"] = "Araç güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var v = await _vehicles.GetByIdAsync(id);
        if (v is null) return NotFound();

        var rentals = await _rentals.FindAsync(r => r.VehicleId == id);
        if (rentals.Any())
        {
            TempData["Error"] = "Bu araca bağlı kiralama kayıtları var, önce onları silin.";
            return RedirectToAction(nameof(Index));
        }

        _vehicles.Remove(v);
        await _vehicles.SaveAsync();
        TempData["Success"] = "Araç silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>AJAX: araç müsaitlik durumunu değiştirir (sayfa yenilenmez).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var v = await _vehicles.GetByIdAsync(id);
        if (v is null) return Json(new { ok = false, message = "Araç bulunamadı." });

        v.Status = v.Status switch
        {
            VehicleStatus.Available => VehicleStatus.Maintenance,
            VehicleStatus.Maintenance => VehicleStatus.Available,
            _ => v.Status
        };

        if (v.Status == VehicleStatus.Rented)
            return Json(new { ok = false, message = "Kirada olan aracın durumu kiralama ekranından değişir." });

        _vehicles.Update(v);
        await _vehicles.SaveAsync();

        return Json(new
        {
            ok = true,
            status = (int)v.Status,
            statusText = v.StatusText,
            message = $"{v.Plate} → {v.StatusText}"
        });
    }

    /// <summary>AJAX: verilen tarih aralığında araç müsait mi?</summary>
    [HttpGet]
    public async Task<IActionResult> CheckAvailability(int id, DateTime start, DateTime end)
    {
        var v = await _vehicles.GetByIdAsync(id);
        if (v is null) return Json(new AvailabilityResultViewModel { Message = "Araç bulunamadı." });

        var days = Math.Max(1, (end.Date - start.Date).Days);
        if (end.Date <= start.Date)
            return Json(new AvailabilityResultViewModel { Available = false, Message = "Bitiş tarihi başlangıçtan sonra olmalı.", Days = 0 });

        var free = v.Status != VehicleStatus.Maintenance
                   && await _rentals.IsVehicleAvailableAsync(id, start, end);

        return Json(new AvailabilityResultViewModel
        {
            Available = free,
            Days = days,
            TotalPrice = days * v.DailyPrice,
            Message = free ? "Araç bu tarihlerde müsait." : "Araç bu tarihlerde dolu."
        });
    }
}

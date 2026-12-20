using AutoMapper;
using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.Services;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize(Roles = "Admin")]
public class VehiclesController : Controller
{
    private readonly VehicleRepository _vehicles;
    private readonly BrandRepository _brands;
    private readonly CategoryRepository _categories;
    private readonly RentalRepository _rentals;
    private readonly BookingService _booking;
    private readonly NotificationPublisher _notify;
    private readonly IMapper _mapper;

    public VehiclesController(VehicleRepository vehicles, BrandRepository brands,
        CategoryRepository categories, RentalRepository rentals, BookingService booking,
        NotificationPublisher notify, IMapper mapper)
    {
        _vehicles = vehicles;
        _brands = brands;
        _categories = categories;
        _rentals = rentals;
        _booking = booking;
        _notify = notify;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index(string? search, int? brandId, VehicleStatus? status)
    {
        var items = await _vehicles.SearchAsync(search, brandId, status);
        var all = await _vehicles.GetAllAsync();

        var vm = new VehicleListViewModel
        {
            Items = _mapper.Map<List<VehicleRowViewModel>>(items),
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
        if (_vehicles.Where(v => v.Plate == vm.Plate.Trim()).Any())
            ModelState.AddModelError(nameof(vm.Plate), "Bu plaka zaten kayıtlı.");

        if (!ModelState.IsValid)
        {
            vm.Brands = await _brands.GetAllAsync();
            vm.Categories = await _categories.GetAllAsync();
            return View(vm);
        }

        vm.Plate = vm.Plate.Trim().ToUpperInvariant();
        vm.Model = vm.Model.Trim();
        var vehicle = _mapper.Map<Vehicle>(vm);

        await _vehicles.AddAsync(vehicle);
        TempData["Success"] = "Araç eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var v = await _vehicles.GetByIdAsync(id);
        if (v is null) return NotFound();

        var vm = _mapper.Map<VehicleFormViewModel>(v);
        vm.Brands = await _brands.GetAllAsync();
        vm.Categories = await _categories.GetAllAsync();
        return View(vm);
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

        vm.Plate = vm.Plate.Trim().ToUpperInvariant();
        vm.Model = vm.Model.Trim();
        _mapper.Map(vm, v);

        await _vehicles.UpdateAsync(v);
        TempData["Success"] = "Araç güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var v = await _vehicles.GetByIdAsync(id);
        if (v is null) return NotFound();

        if (_rentals.Where(r => r.VehicleId == id).Any())
        {
            TempData["Error"] = "Bu araca bağlı kiralama kayıtları var, önce onları silin.";
            return RedirectToAction(nameof(Index));
        }

        await _vehicles.DeleteAsync(v.Id);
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

        await _vehicles.UpdateAsync(v);

        await _notify.PublishAsync("Araç durumu değişti", $"{v.Plate} → {v.StatusText}", "/Vehicles", "vehicle");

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
        var check = await _booking.CheckAsync(id, start, end);
        return Json(new AvailabilityResultViewModel
        {
            Available = check.Ok,
            Days = check.Days,
            TotalPrice = check.TotalPrice,
            Message = check.Message
        });
    }
}

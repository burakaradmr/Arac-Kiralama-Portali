using AutoMapper;
using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.Services;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Controllers;

/// <summary>Genel (müşteri) araç vitrini — herkese açık, üyelik gerekmez.</summary>
[AllowAnonymous]
public class CatalogController : Controller
{
    private readonly VehicleRepository _vehicles;
    private readonly BrandRepository _brands;
    private readonly CategoryRepository _categories;
    private readonly RentalRepository _rentals;
    private readonly BookingService _booking;
    private readonly IMapper _mapper;

    public CatalogController(VehicleRepository vehicles, BrandRepository brands, CategoryRepository categories,
        RentalRepository rentals, BookingService booking, IMapper mapper)
    {
        _vehicles = vehicles;
        _brands = brands;
        _categories = categories;
        _rentals = rentals;
        _booking = booking;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index(string? search, int? brandId, int? categoryId, DateTime? start, DateTime? end)
    {
        ViewData["Title"] = "Araçlar";
        var vehicles = await _vehicles.SearchAsync(search, brandId, null);
        if (categoryId.HasValue && categoryId.Value > 0)
            vehicles = vehicles.Where(v => v.CategoryId == categoryId.Value).ToList();

        var vm = new CatalogViewModel
        {
            Brands = await _brands.GetAllAsync(),
            Categories = await _categories.GetAllAsync(),
            Search = search,
            BrandId = brandId,
            CategoryId = categoryId,
            StartDate = start,
            EndDate = end,
            TotalCount = vehicles.Count
        };

        var datesOk = start.HasValue && end.HasValue;
        if (datesOk)
        {
            if (start!.Value.Date < DateTime.Today) { datesOk = false; vm.DateMessage = "Geçmiş tarih seçilemez; tarihleri güncelleyin."; }
            else if (end!.Value.Date <= start.Value.Date) { datesOk = false; vm.DateMessage = "Bitiş tarihi başlangıçtan sonra olmalı."; }
        }

        var busy = new HashSet<int>();
        if (datesOk)
        {
            var s = start!.Value.Date;
            var e = end!.Value.Date;
            busy = (await _rentals.Where(r => r.Status != RentalStatus.Cancelled && r.Status != RentalStatus.Completed
                                              && r.StartDate < e && s < r.EndDate)
                                  .Select(r => r.VehicleId).ToListAsync()).ToHashSet();
        }

        var rows = _mapper.Map<List<VehicleRowViewModel>>(vehicles)
            .Select(v => new CatalogItemViewModel
            {
                Vehicle = v,
                Available = v.Status != VehicleStatus.Maintenance && (!datesOk || !busy.Contains(v.Id)),
                StartDate = datesOk ? start : null,
                EndDate = datesOk ? end : null
            })
            .ToList();

        if (datesOk)
            rows = rows.OrderByDescending(r => r.Available).ThenBy(r => r.Vehicle.DailyPrice).ToList();

        vm.Items = rows;
        vm.AvailableCount = rows.Count(r => r.Available);
        return View(vm);
    }

    public async Task<IActionResult> Details(int id, DateTime? start, DateTime? end)
    {
        var vehicle = await _vehicles.GetDetailsAsync(id);
        if (vehicle is null) return NotFound();

        ViewData["Title"] = vehicle.Brand?.Name + " " + vehicle.Model;
        var form = new ReservationFormViewModel
        {
            VehicleId = vehicle.Id,
            StartDate = start ?? DateTime.Today,
            EndDate = end ?? (start ?? DateTime.Today).AddDays(3)
        };
        return View(await BuildAsync(vehicle, form));
    }

    /// <summary>AJAX: vitrindeki araç için tarih aralığı müsait mi? (JSON)</summary>
    [HttpGet]
    public async Task<IActionResult> CheckAvailability(int id, DateTime start, DateTime end)
    {
        var check = await _booking.CheckAsync(id, start, end);
        return Json(new { available = check.Ok, days = check.Days, totalPrice = check.TotalPrice, message = check.Message });
    }

    private async Task<ReservationCreateViewModel> BuildAsync(Vehicle vehicle, ReservationFormViewModel form)
    {
        var check = await _booking.CheckAsync(vehicle.Id, form.StartDate, form.EndDate);
        return new ReservationCreateViewModel
        {
            Vehicle = _mapper.Map<VehicleRowViewModel>(vehicle),
            Form = form,
            Available = check.Ok,
            Message = check.Message,
            Days = check.Days,
            TotalPrice = check.TotalPrice
        };
    }
}

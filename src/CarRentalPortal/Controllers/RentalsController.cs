using AutoMapper;
using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.Services;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize(Roles = "Admin")]
public class RentalsController : Controller
{
    private readonly RentalRepository _rentals;
    private readonly VehicleRepository _vehicles;
    private readonly CustomerRepository _customers;
    private readonly BookingService _booking;
    private readonly NotificationPublisher _notify;
    private readonly IMapper _mapper;

    public RentalsController(RentalRepository rentals, VehicleRepository vehicles, CustomerRepository customers,
        BookingService booking, NotificationPublisher notify, IMapper mapper)
    {
        _rentals = rentals;
        _vehicles = vehicles;
        _customers = customers;
        _booking = booking;
        _notify = notify;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index(string? search, RentalStatus? status)
    {
        var items = await _rentals.SearchAsync(search, status);
        var all = await _rentals.GetAllAsync();

        var vm = new RentalListViewModel
        {
            Items = _mapper.Map<List<RentalRowViewModel>>(items),
            Status = status,
            Search = search,
            TotalCount = all.Count,
            ActiveCount = all.Count(r => r.Status == RentalStatus.Active || r.Status == RentalStatus.Reserved),
            TotalRevenue = all.Where(r => r.Status != RentalStatus.Cancelled).Sum(r => r.TotalPrice)
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? vehicleId)
    {
        return View(await BuildFormAsync(new RentalFormViewModel { VehicleId = vehicleId ?? 0 }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RentalFormViewModel vm)
    {
        await ValidateRentalAsync(vm, null);

        if (!ModelState.IsValid)
            return View(await BuildFormAsync(vm));

        var vehicle = await _vehicles.GetByIdAsync(vm.VehicleId);
        if (vehicle is null) return NotFound();

        var days = Math.Max(1, (vm.EndDate.Date - vm.StartDate.Date).Days);
        var rental = _mapper.Map<Rental>(vm);
        rental.StartDate = vm.StartDate.Date;
        rental.EndDate = vm.EndDate.Date;
        rental.TotalPrice = days * vehicle.DailyPrice;

        await _rentals.AddAsync(rental);
        await SyncVehicleStatusAsync(rental, oldVehicleId: 0);

        await _notify.PublishAsync("Yeni kiralama",
            $"{rental.StartDate:dd.MM.yyyy}–{rental.EndDate:dd.MM.yyyy} · {rental.TotalPrice:C2} · #{rental.Id}",
            "/Rentals", "request");

        TempData["Success"] = $"Kiralama oluşturuldu. Toplam: {rental.TotalPrice:C2}";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await _rentals.GetByIdAsync(id);
        if (r is null) return NotFound();

        var vm = _mapper.Map<RentalFormViewModel>(r);
        return View(await BuildFormAsync(vm));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(RentalFormViewModel vm)
    {
        var r = await _rentals.GetByIdAsync(vm.Id);
        if (r is null) return NotFound();

        await ValidateRentalAsync(vm, vm.Id);
        if (!ModelState.IsValid)
            return View(await BuildFormAsync(vm));

        var vehicle = await _vehicles.GetByIdAsync(vm.VehicleId);
        if (vehicle is null) return NotFound();

        var days = Math.Max(1, (vm.EndDate.Date - vm.StartDate.Date).Days);
        var oldVehicleId = r.VehicleId;

        _mapper.Map(vm, r);
        r.StartDate = vm.StartDate.Date;
        r.EndDate = vm.EndDate.Date;
        r.TotalPrice = days * vehicle.DailyPrice;

        await _rentals.UpdateAsync(r);
        await SyncVehicleStatusAsync(r, oldVehicleId);
        TempData["Success"] = "Kiralama güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var r = await _rentals.GetByIdAsync(id);
        if (r is null) return NotFound();

        var oldVehicleId = r.VehicleId;
        r.Status = RentalStatus.Cancelled;
        await _rentals.UpdateAsync(r);
        await SyncVehicleStatusAsync(r, oldVehicleId);

        await _notify.PublishAsync("Kiralama iptal edildi", $"#{r.Id} numaralı kiralama iptal edildi.", "/Rentals", "warning");
        TempData["Success"] = "Kiralama iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await _rentals.GetByIdAsync(id);
        if (r is null) return NotFound();

        var oldVehicleId = r.VehicleId;
        await _rentals.DeleteAsync(id);
        await RefreshVehicleAvailabilityAsync(oldVehicleId);
        TempData["Success"] = "Kiralama silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>AJAX: seçilen araç + tarih aralığı için müsaitlik ve fiyat döner (kural: BookingService).</summary>
    [HttpGet]
    public async Task<IActionResult> CheckAvailability(int vehicleId, DateTime start, DateTime end, int? rentalId)
    {
        var check = await _booking.CheckAsync(vehicleId, start, end, rentalId);
        return Json(new AvailabilityResultViewModel
        {
            Available = check.Ok,
            Days = check.Days,
            TotalPrice = check.TotalPrice,
            Message = check.Message
        });
    }

    private async Task ValidateRentalAsync(RentalFormViewModel vm, int? excludeId)
    {
        if (await _customers.GetByIdAsync(vm.CustomerId) is null)
            ModelState.AddModelError(nameof(vm.CustomerId), "Müşteri bulunamadı.");

        var check = await _booking.CheckAsync(vm.VehicleId, vm.StartDate, vm.EndDate, excludeId);
        if (check.Ok) return;

        if (!string.IsNullOrEmpty(check.Field))
            ModelState.AddModelError(check.Field, check.Message);
        else
            ModelState.AddModelError(string.Empty, check.Message);
    }

    /// <summary>
    /// Kiralama eklendiğinde/düzenlendiğinde/iptal edildiğinde aracın "Kirada/Müsait" durumunu
    /// etkin kiralamalara göre günceller (bakımdaki araca dokunmaz).
    /// </summary>
    private async Task SyncVehicleStatusAsync(Rental rental, int oldVehicleId)
    {
        if (oldVehicleId > 0 && oldVehicleId != rental.VehicleId)
            await RefreshVehicleAvailabilityAsync(oldVehicleId);

        if (rental.Status == RentalStatus.Active)
        {
            var vehicle = await _vehicles.GetByIdAsync(rental.VehicleId);
            if (vehicle is not null && vehicle.Status != VehicleStatus.Maintenance && vehicle.Status != VehicleStatus.Rented)
            {
                vehicle.Status = VehicleStatus.Rented;
                await _vehicles.UpdateAsync(vehicle);
            }
            return;
        }

        await RefreshVehicleAvailabilityAsync(rental.VehicleId);
    }

    /// <summary>Bugün/yarın aralığında başka etkin kiralama yoksa aracı "Müsait" yapar.</summary>
    private async Task RefreshVehicleAvailabilityAsync(int vehicleId)
    {
        var vehicle = await _vehicles.GetByIdAsync(vehicleId);
        if (vehicle is null || vehicle.Status == VehicleStatus.Maintenance) return;

        var free = await _rentals.IsVehicleAvailableAsync(vehicleId, DateTime.Today, DateTime.Today.AddDays(1));
        var desired = free ? VehicleStatus.Available : VehicleStatus.Rented;
        if (vehicle.Status != desired)
        {
            vehicle.Status = desired;
            await _vehicles.UpdateAsync(vehicle);
        }
    }

    private async Task<RentalFormViewModel> BuildFormAsync(RentalFormViewModel vm)
    {
        vm.Vehicles = (await _vehicles.SearchAsync(null, null, null))
            .OrderBy(v => v.Plate).ToList();
        vm.Customers = (await _customers.GetAllAsync()).OrderBy(c => c.FullName).ToList();
        return vm;
    }
}

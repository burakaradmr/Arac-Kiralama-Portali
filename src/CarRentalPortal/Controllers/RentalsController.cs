using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize]
public class RentalsController : Controller
{
    private readonly IRentalRepository _rentals;
    private readonly IVehicleRepository _vehicles;
    private readonly ICustomerRepository _customers;

    public RentalsController(IRentalRepository rentals, IVehicleRepository vehicles, ICustomerRepository customers)
    {
        _rentals = rentals;
        _vehicles = vehicles;
        _customers = customers;
    }

    public async Task<IActionResult> Index(string? search, RentalStatus? status)
    {
        var items = await _rentals.SearchAsync(search, status);
        var all = await _rentals.GetAllAsync();

        var vm = new RentalListViewModel
        {
            Items = items.Select(r => new RentalRowViewModel
            {
                Id = r.Id,
                Vehicle = $"{r.Vehicle?.Brand?.Name} {r.Vehicle?.Model}",
                Plate = r.Vehicle?.Plate ?? "-",
                Customer = r.Customer?.FullName ?? "-",
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                TotalPrice = r.TotalPrice,
                Status = r.StatusText
            }).ToList(),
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
        var rental = new Rental
        {
            VehicleId = vm.VehicleId,
            CustomerId = vm.CustomerId,
            StartDate = vm.StartDate.Date,
            EndDate = vm.EndDate.Date,
            Status = vm.Status,
            Notes = vm.Notes,
            TotalPrice = days * vehicle.DailyPrice
        };

        await _rentals.AddAsync(rental);

        if (vm.Status == RentalStatus.Active || vm.StartDate.Date <= DateTime.Today && vm.Status != RentalStatus.Cancelled)
            vehicle.Status = VehicleStatus.Rented;

        _vehicles.Update(vehicle);
        await _rentals.SaveAsync();

        TempData["Success"] = $"Kiralama oluşturuldu. Toplam: {rental.TotalPrice:C2}";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await _rentals.GetByIdAsync(id);
        if (r is null) return NotFound();

        return View(await BuildFormAsync(new RentalFormViewModel
        {
            Id = r.Id,
            VehicleId = r.VehicleId,
            CustomerId = r.CustomerId,
            StartDate = r.StartDate,
            EndDate = r.EndDate,
            Status = r.Status,
            Notes = r.Notes,
            TotalPrice = r.TotalPrice
        }));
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
        var days = Math.Max(1, (vm.EndDate.Date - vm.StartDate.Date).Days);

        r.VehicleId = vm.VehicleId;
        r.CustomerId = vm.CustomerId;
        r.StartDate = vm.StartDate.Date;
        r.EndDate = vm.EndDate.Date;
        r.Status = vm.Status;
        r.Notes = vm.Notes;
        r.TotalPrice = days * (vehicle?.DailyPrice ?? 0);

        _rentals.Update(r);
        await _rentals.SaveAsync();
        TempData["Success"] = "Kiralama güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var r = await _rentals.GetByIdAsync(id);
        if (r is null) return NotFound();

        r.Status = RentalStatus.Cancelled;
        _rentals.Update(r);

        var v = await _vehicles.GetByIdAsync(r.VehicleId);
        if (v is not null && v.Status == VehicleStatus.Rented)
        {
            v.Status = VehicleStatus.Available;
            _vehicles.Update(v);
        }

        await _rentals.SaveAsync();
        TempData["Success"] = "Kiralama iptal edildi, araç müsait duruma alındı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await _rentals.GetByIdAsync(id);
        if (r is null) return NotFound();

        _rentals.Remove(r);
        await _rentals.SaveAsync();
        TempData["Success"] = "Kiralama silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>AJAX: seçilen araç + tarih aralığı için müsaitlik ve fiyat döner.</summary>
    [HttpGet]
    public async Task<IActionResult> CheckAvailability(int vehicleId, DateTime start, DateTime end, int? rentalId)
    {
        var vehicle = await _vehicles.GetByIdAsync(vehicleId);
        if (vehicle is null)
            return Json(new AvailabilityResultViewModel { Message = "Araç seçilmedi." });

        var days = Math.Max(0, (end.Date - start.Date).Days);
        if (days <= 0)
            return Json(new AvailabilityResultViewModel { Available = false, Days = 0, Message = "Bitiş tarihi başlangıçtan sonra olmalı." });

        // AJAX ve sunucu tarafı aynı kuralı kullanır: bakımdaki araç kiralanamaz.
        var usable = await VehicleUsableAsync(vehicleId);
        if (!usable.Ok)
            return Json(new AvailabilityResultViewModel { Available = false, Days = days, Message = usable.Message });

        var free = await _rentals.IsVehicleAvailableAsync(vehicleId, start, end, rentalId);

        return Json(new AvailabilityResultViewModel
        {
            Available = free,
            Days = days,
            TotalPrice = days * vehicle.DailyPrice,
            Message = free ? "Bu tarihlerde müsait." : "Bu tarihlerde başka bir kiralama var."
        });
    }

    private async Task ValidateRentalAsync(RentalFormViewModel vm, int? excludeId)
    {
        if (vm.EndDate.Date <= vm.StartDate.Date)
            ModelState.AddModelError(nameof(vm.EndDate), "Bitiş tarihi başlangıçtan sonra olmalı.");

        if (vm.StartDate.Date < DateTime.Today)
            ModelState.AddModelError(nameof(vm.StartDate), "Geçmiş tarih seçilemez.");

        // Bakımdaki araç rezerve edilemez (AJAX ile aynı kural).
        var usable = await VehicleUsableAsync(vm.VehicleId);
        if (!usable.Ok)
        {
            ModelState.AddModelError(nameof(vm.VehicleId), usable.Message);
            return;
        }

        if (ModelState.IsValid && !await _rentals.IsVehicleAvailableAsync(vm.VehicleId, vm.StartDate, vm.EndDate, excludeId))
            ModelState.AddModelError(string.Empty, "Seçilen araç bu tarih aralığında dolu.");
    }

    /// <summary>Aracın kiralanabilir olup olmadığını tek yerden belirler (AJAX + POST aynı kural).</summary>
    private async Task<(bool Ok, string Message)> VehicleUsableAsync(int vehicleId)
    {
        var vehicle = await _vehicles.GetByIdAsync(vehicleId);
        if (vehicle is null)
            return (false, "Araç seçilmedi.");

        if (vehicle.Status == VehicleStatus.Maintenance)
            return (false, "Araç bakımda olduğu için kiralanamaz.");

        return (true, string.Empty);
    }

    private async Task<RentalFormViewModel> BuildFormAsync(RentalFormViewModel vm)
    {
        vm.Vehicles = (await _vehicles.SearchAsync(null, null, null))
            .OrderBy(v => v.Plate).ToList();
        vm.Customers = (await _customers.GetAllAsync()).OrderBy(c => c.FullName).ToList();
        return vm;
    }
}

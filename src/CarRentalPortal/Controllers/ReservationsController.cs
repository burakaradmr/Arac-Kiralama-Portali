using AutoMapper;
using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.Services;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Controllers;

/// <summary>Müşteri sayfaları: kiralama talebi gönderme, rezervasyonlarını görme, iptal etme.</summary>
[Authorize]
public class ReservationsController : Controller
{
    private readonly UserManager<AppUser> _users;
    private readonly CustomerRepository _customers;
    private readonly VehicleRepository _vehicles;
    private readonly RentalRepository _rentals;
    private readonly BookingService _booking;
    private readonly NotificationPublisher _notify;
    private readonly IMapper _mapper;

    public ReservationsController(UserManager<AppUser> users, CustomerRepository customers, VehicleRepository vehicles,
        RentalRepository rentals, BookingService booking, NotificationPublisher notify, IMapper mapper)
    {
        _users = users;
        _customers = customers;
        _vehicles = vehicles;
        _rentals = rentals;
        _booking = booking;
        _notify = notify;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Rezervasyonlarım";
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var customer = await _customers.GetByAppUserIdAsync(user.Id);
        var items = customer is null
            ? new List<Rental>()
            : await _rentals.GetByCustomerAsync(customer.Id);

        return View(new MyReservationsViewModel
        {
            Items = _mapper.Map<List<ReservationRowViewModel>>(items)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? vehicleId, DateTime? start, DateTime? end)
    {
        ViewData["Title"] = "Kiralama talebi";
        if (vehicleId is null or <= 0) return RedirectToAction("Index", "Catalog");

        var vehicle = await _vehicles.GetDetailsAsync(vehicleId.Value);
        if (vehicle is null) return NotFound();

        var form = new ReservationFormViewModel
        {
            VehicleId = vehicle.Id,
            StartDate = start ?? DateTime.Today,
            EndDate = end ?? (start ?? DateTime.Today).AddDays(3)
        };
        return View(await BuildAsync(vehicle, form));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationCreateViewModel wrap)
    {
        ViewData["Title"] = "Kiralama talebi";
        var form = wrap.Form;
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var vehicle = await _vehicles.GetDetailsAsync(form.VehicleId);
        if (vehicle is null) return NotFound();

        // Sunucu tarafı doğrulama: AJAX kutusu atlatılsa bile geçmiş tarih / bakım / çakışma reddedilir.
        var check = await _booking.CheckAsync(form.VehicleId, form.StartDate, form.EndDate);
        if (!check.Ok)
        {
            if (!string.IsNullOrEmpty(check.Field)) ModelState.AddModelError("Form." + check.Field, check.Message);
            else ModelState.AddModelError(string.Empty, check.Message);
        }
        if (!string.IsNullOrWhiteSpace(form.Phone)) form.Phone = form.Phone.Trim();

        if (!ModelState.IsValid)
            return View(await BuildAsync(vehicle, form));

        // Kullanıcı hesabına bağlı müşteri kaydı: ilk talepte oluşturulur, sonrakilerde güncellenir.
        var customer = await _customers.Where(c => c.AppUserId == user.Id).FirstOrDefaultAsync();
        if (customer is null)
        {
            customer = new Customer
            {
                AppUserId = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? $"{user.UserName}@yerel.local",
                Phone = form.Phone,
                LicenseNo = string.IsNullOrWhiteSpace(form.LicenseNo) ? null : form.LicenseNo.Trim()
            };
            await _customers.AddAsync(customer);
        }
        else
        {
            customer.FullName = string.IsNullOrWhiteSpace(user.FullName) ? customer.FullName : user.FullName;
            customer.Phone = form.Phone;
            if (!string.IsNullOrWhiteSpace(form.LicenseNo)) customer.LicenseNo = form.LicenseNo.Trim();
            await _customers.UpdateAsync(customer);
        }

        var rental = new Rental
        {
            VehicleId = vehicle.Id,
            CustomerId = customer.Id,
            StartDate = form.StartDate.Date,
            EndDate = form.EndDate.Date,
            TotalPrice = check.TotalPrice,
            Status = RentalStatus.Reserved,
            Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim()
        };
        await _rentals.AddAsync(rental);

        if (rental.StartDate <= DateTime.Today && vehicle.Status != VehicleStatus.Maintenance)
        {
            var tracked = await _vehicles.GetByIdAsync(vehicle.Id);
            if (tracked is not null)
            {
                tracked.Status = VehicleStatus.Rented;
                await _vehicles.UpdateAsync(tracked);
            }
        }

        await _notify.PublishAsync("Yeni kiralama talebi",
            $"{user.FullName} · {vehicle.Plate} · {rental.StartDate:dd.MM.yyyy}–{rental.EndDate:dd.MM.yyyy} ({check.Days} gün)",
            "/Rentals", "request");

        TempData["Success"] = $"Kiralama talebiniz alındı ({rental.StartDate:dd.MM.yyyy}–{rental.EndDate:dd.MM.yyyy} · {rental.TotalPrice:C2}). Yönetici onayından sonra durum güncellenir.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var details = await _rentals.GetDetailsAsync(id);
        if (details is null) return NotFound();
        if (details.Customer?.AppUserId != user.Id) return Forbid();

        if (details.Status != RentalStatus.Reserved)
        {
            TempData["Error"] = "Yalnızca onay bekleyen rezervasyonlar iptal edilebilir.";
            return RedirectToAction(nameof(Index));
        }

        var rental = await _rentals.GetByIdAsync(id);
        if (rental is null) return NotFound();
        rental.Status = RentalStatus.Cancelled;
        await _rentals.UpdateAsync(rental);

        // Araç "Kirada" görünüyorsa ve bugün/yarın için başka etkin kiralama kalmadıysa müsait yap.
        if (await _rentals.IsVehicleAvailableAsync(rental.VehicleId, DateTime.Today, DateTime.Today.AddDays(1), rental.Id))
        {
            var vehicle = await _vehicles.GetByIdAsync(rental.VehicleId);
            if (vehicle is not null && vehicle.Status == VehicleStatus.Rented)
            {
                vehicle.Status = VehicleStatus.Available;
                await _vehicles.UpdateAsync(vehicle);
            }
        }

        await _notify.PublishAsync("Kiralama iptal edildi", $"{user.FullName} · #{rental.Id} numaralı rezervasyonunu iptal etti.", "/Rentals", "warning");
        TempData["Success"] = "Rezervasyonunuz iptal edildi.";
        return RedirectToAction(nameof(Index));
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

using CarRentalPortal.Models;
using CarRentalPortal.Repositories;

namespace CarRentalPortal.Services;

/// <summary>Kiralanabilirlik sonucu. Field: hata hangi form alanına ait (VehicleId/StartDate/EndDate/"").</summary>
public record BookingCheck(bool Ok, string Message, int Days, decimal TotalPrice, string Field = "");

/// <summary>
/// "Araç bu tarihlerde kiralanabilir mi?" kuralının tek kaynağı.
/// Admin panelindeki AJAX/POST doğrulaması, genel vitrin ve müşteri kiralama talebi
/// bu aynı servisi çağırır; kural iki yere kopyalanmaz.
/// </summary>
public class BookingService
{
    private readonly VehicleRepository _vehicles;
    private readonly RentalRepository _rentals;

    public BookingService(VehicleRepository vehicles, RentalRepository rentals)
    {
        _vehicles = vehicles;
        _rentals = rentals;
    }

    public async Task<BookingCheck> CheckAsync(int vehicleId, DateTime start, DateTime end, int? excludeRentalId = null)
    {
        var s = start.Date;
        var e = end.Date;

        var vehicle = await _vehicles.GetByIdAsync(vehicleId);
        if (vehicle is null)
            return new BookingCheck(false, "Araç seçilmedi.", 0, 0m, "VehicleId");

        if (e <= s)
            return new BookingCheck(false, "Bitiş tarihi başlangıçtan sonra olmalı.", 0, 0m, "EndDate");

        if (s < DateTime.Today)
            return new BookingCheck(false, "Geçmiş tarih seçilemez.", 0, 0m, "StartDate");

        var days = (e - s).Days;
        if (days > 365)
            return new BookingCheck(false, "Kiralama süresi en fazla 365 gün olabilir.", days, 0m, "EndDate");

        if (vehicle.Status == VehicleStatus.Maintenance)
            return new BookingCheck(false, "Araç bakımda olduğu için kiralanamaz.", days, 0m, "VehicleId");

        var free = await _rentals.IsVehicleAvailableAsync(vehicleId, s, e, excludeRentalId);
        var total = days * vehicle.DailyPrice;

        return free
            ? new BookingCheck(true, "Bu tarihlerde müsait.", days, total)
            : new BookingCheck(false, "Seçilen araç bu tarih aralığında dolu.", days, total);
    }
}

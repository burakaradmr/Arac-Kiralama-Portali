using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalPortal.Controllers;

[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly VehicleRepository _vehicles;
    private readonly RentalRepository _rentals;
    private readonly CustomerRepository _customers;

    public DashboardController(VehicleRepository vehicles, RentalRepository rentals, CustomerRepository customers)
    {
        _vehicles = vehicles;
        _rentals = rentals;
        _customers = customers;
    }

    public async Task<IActionResult> Index()
    {
        var rentals = await _rentals.SearchAsync(null, null);
        var vehicles = await _vehicles.SearchAsync(null, null, null);

        var vm = new DashboardViewModel
        {
            TotalVehicles = vehicles.Count,
            AvailableVehicles = vehicles.Count(v => v.Status == VehicleStatus.Available),
            MaintenanceVehicles = vehicles.Count(v => v.Status == VehicleStatus.Maintenance),
            TotalCustomers = (await _customers.GetAllAsync()).Count,
            TotalRentals = rentals.Count,
            ActiveRentals = rentals.Count(r => r.Status == RentalStatus.Active || r.Status == RentalStatus.Reserved),
            TotalRevenue = rentals.Where(r => r.Status != RentalStatus.Cancelled).Sum(r => r.TotalPrice),
            MonthlyRevenue = rentals.Where(r => r.Status != RentalStatus.Cancelled
                                                && r.StartDate.Month == DateTime.Today.Month
                                                && r.StartDate.Year == DateTime.Today.Year)
                                     .Sum(r => r.TotalPrice),
            RecentRentals = rentals.Take(6).Select(r => new RentalRowViewModel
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
            BrandStats = vehicles.GroupBy(v => v.Brand?.Name ?? "Diğer")
                                 .Select(g => new BrandStatViewModel
                                 {
                                     Brand = g.Key,
                                     Count = g.Count(),
                                     Revenue = rentals.Where(r => r.Vehicle?.Brand?.Name == g.Key
                                                                  && r.Status != RentalStatus.Cancelled)
                                                      .Sum(r => r.TotalPrice)
                                 }).OrderByDescending(x => x.Count).ToList()
        };

        return View(vm);
    }
}

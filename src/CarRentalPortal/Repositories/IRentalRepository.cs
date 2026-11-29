using CarRentalPortal.Models;

namespace CarRentalPortal.Repositories;

public interface IRentalRepository : IRepository<Rental>
{
    Task<bool> IsVehicleAvailableAsync(int vehicleId, DateTime start, DateTime end, int? excludeRentalId = null);
    Task<List<Rental>> SearchAsync(string? search, RentalStatus? status);
    Task<Rental?> GetDetailsAsync(int id);
    Task<decimal> TotalRevenueAsync();
    Task<int> CountAsync(RentalStatus? status = null);
}

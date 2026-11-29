using CarRentalPortal.Models;

namespace CarRentalPortal.Repositories;

public interface IVehicleRepository : IRepository<Vehicle>
{
    Task<List<Vehicle>> SearchAsync(string? search, int? brandId, VehicleStatus? status);
    Task<Vehicle?> GetDetailsAsync(int id);
    Task<int> CountAsync(VehicleStatus? status = null);
}

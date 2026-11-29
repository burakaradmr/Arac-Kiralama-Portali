using CarRentalPortal.Data;
using CarRentalPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Repositories;

public class RentalRepository : Repository<Rental>, IRentalRepository
{
    public RentalRepository(AppDbContext context) : base(context) { }

    /// <summary>
    /// Tarih çakışması kontrolü: iptal edilmemiş kiralamalarda
    /// yeni aralık mevcut aralıkla kesişiyorsa araç müsait değildir.
    /// </summary>
    public async Task<bool> IsVehicleAvailableAsync(int vehicleId, DateTime start, DateTime end, int? excludeRentalId = null)
    {
        var s = start.Date;
        var e = end.Date;
        if (e <= s) return false;

        var clash = await Set.AsNoTracking().AnyAsync(r =>
            r.VehicleId == vehicleId &&
            r.Status != RentalStatus.Cancelled &&
            r.Status != RentalStatus.Completed &&
            (excludeRentalId == null || r.Id != excludeRentalId) &&
            r.StartDate < e && s < r.EndDate);

        return !clash;
    }

    public async Task<List<Rental>> SearchAsync(string? search, RentalStatus? status)
    {
        var q = Set.AsNoTracking()
            .Include(r => r.Vehicle).ThenInclude(v => v!.Brand)
            .Include(r => r.Customer)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(r => r.Customer!.FullName.Contains(s) || r.Vehicle!.Plate.Contains(s));
        }
        if (status.HasValue)
            q = q.Where(r => r.Status == status.Value);

        return await q.OrderByDescending(r => r.StartDate).ToListAsync();
    }

    public Task<Rental?> GetDetailsAsync(int id) =>
        Set.AsNoTracking()
            .Include(r => r.Vehicle).ThenInclude(v => v!.Brand)
            .Include(r => r.Customer)
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<decimal> TotalRevenueAsync() =>
        await Set.Where(r => r.Status != RentalStatus.Cancelled)
                 .SumAsync(r => (decimal?)r.TotalPrice) ?? 0m;

    public Task<int> CountAsync(RentalStatus? status = null) =>
        status.HasValue ? Set.CountAsync(r => r.Status == status.Value) : Set.CountAsync();
}

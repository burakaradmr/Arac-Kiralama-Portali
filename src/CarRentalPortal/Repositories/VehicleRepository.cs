using CarRentalPortal.Data;
using CarRentalPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Repositories;

public class VehicleRepository : GenericRepository<Vehicle>
{
    public VehicleRepository(AppDbContext context) : base(context) { }

    public async Task<List<Vehicle>> SearchAsync(string? search, int? brandId, VehicleStatus? status)
    {
        var q = _context.Set<Vehicle>().AsNoTracking().Include(v => v.Brand).Include(v => v.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(v => v.Plate.Contains(s) || v.Model.Contains(s));
        }
        if (brandId.HasValue && brandId.Value > 0)
            q = q.Where(v => v.BrandId == brandId.Value);
        if (status.HasValue)
            q = q.Where(v => v.Status == status.Value);

        return await q.OrderBy(v => v.Plate).ToListAsync();
    }

    public Task<Vehicle?> GetDetailsAsync(int id) =>
        _context.Set<Vehicle>().AsNoTracking().Include(v => v.Brand).Include(v => v.Category)
           .FirstOrDefaultAsync(v => v.Id == id);

    public Task<int> CountAsync(VehicleStatus? status = null) =>
        status.HasValue ? _context.Set<Vehicle>().CountAsync(v => v.Status == status.Value) : _context.Set<Vehicle>().CountAsync();
}

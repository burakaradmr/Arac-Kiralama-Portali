using CarRentalPortal.Data;
using CarRentalPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Repositories;

public class CustomerRepository : GenericRepository<Customer>
{
    public CustomerRepository(AppDbContext context) : base(context)
    {
    }

    /// <summary>Üyelik hesabına bağlı müşteri kaydını döner (yoksa null).</summary>
    public Task<Customer?> GetByAppUserIdAsync(int appUserId) =>
        _context.Set<Customer>().AsNoTracking().FirstOrDefaultAsync(c => c.AppUserId == appUserId);
}

using CarRentalPortal.Data;
using CarRentalPortal.Models;

namespace CarRentalPortal.Repositories;

public class BrandRepository : GenericRepository<Brand>
{
    public BrandRepository(AppDbContext context) : base(context)
    {
    }
}

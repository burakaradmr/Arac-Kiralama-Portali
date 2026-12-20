using CarRentalPortal.Data;
using CarRentalPortal.Models;

namespace CarRentalPortal.Repositories;

public class CategoryRepository : GenericRepository<Category>
{
    public CategoryRepository(AppDbContext context) : base(context)
    {
    }
}

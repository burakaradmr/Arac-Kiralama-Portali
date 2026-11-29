using CarRentalPortal.Data;
using CarRentalPortal.Models;

namespace CarRentalPortal.Repositories;

public interface IBrandRepository : IRepository<Brand> { }
public interface ICategoryRepository : IRepository<Category> { }
public interface ICustomerRepository : IRepository<Customer> { }
public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByUsernameAsync(string username);
}

public class BrandRepository : Repository<Brand>, IBrandRepository
{
    public BrandRepository(AppDbContext c) : base(c) { }
}

public class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(AppDbContext c) : base(c) { }
}

public class CustomerRepository : Repository<Customer>, ICustomerRepository
{
    public CustomerRepository(AppDbContext c) : base(c) { }
}

public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(AppDbContext c) : base(c) { }

    public Task<User?> GetByUsernameAsync(string username) =>
        Task.FromResult(Set.FirstOrDefault(u => u.Username == username));
}

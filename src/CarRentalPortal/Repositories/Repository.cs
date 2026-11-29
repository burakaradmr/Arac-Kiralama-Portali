using System.Linq.Expressions;
using CarRentalPortal.Data;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Repositories;

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly AppDbContext Context;
    protected readonly DbSet<T> Set;

    public Repository(AppDbContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    public Task<List<T>> GetAllAsync() => Set.AsNoTracking().ToListAsync();

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        Set.AsNoTracking().Where(predicate).ToListAsync();

    public async Task<T?> GetByIdAsync(int id) => await Set.FindAsync(id);

    public Task AddAsync(T entity) => Set.AddAsync(entity).AsTask();

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public Task<int> SaveAsync() => Context.SaveChangesAsync();

    public async Task<bool> ExistsAsync(int id) => await Set.FindAsync(id) is not null;
}

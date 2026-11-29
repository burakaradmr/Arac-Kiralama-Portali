using CarRentalPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Username).IsUnique();
        b.Entity<Brand>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Vehicle>().HasIndex(x => x.Plate).IsUnique();

        b.Entity<Vehicle>()
            .HasOne(v => v.Brand)
            .WithMany(x => x.Vehicles)
            .HasForeignKey(v => v.BrandId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Vehicle>()
            .HasOne(v => v.Category)
            .WithMany(x => x.Vehicles)
            .HasForeignKey(v => v.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Rental>()
            .HasOne(r => r.Vehicle)
            .WithMany(v => v.Rentals)
            .HasForeignKey(r => r.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Rental>()
            .HasOne(r => r.Customer)
            .WithMany(c => c.Rentals)
            .HasForeignKey(r => r.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Rental>().HasIndex(r => new { r.VehicleId, r.StartDate, r.EndDate });

        // Tarih tutarliligi veritabaninda da zorunlu
        b.Entity<Rental>().ToTable(t => t.HasCheckConstraint("CK_Rentals_Dates", "[EndDate] > [StartDate]"));
        b.Entity<Rental>().ToTable(t => t.HasCheckConstraint("CK_Rentals_Total", "[TotalPrice] >= 0"));
    }
}

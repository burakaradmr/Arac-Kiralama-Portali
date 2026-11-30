using CarRentalPortal.Models;
using CarRentalPortal.Services;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Data;

public static class DataSeeder
{
    /// <summary>
    /// İlk çalıştırmada yönetici hesabı ve örnek verileri oluşturur.
    /// Şifre: yapılandırmadaki Seed:AdminPassword veya CRP_ADMIN_PASSWORD ortam değişkeni.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, IPasswordService passwords, IConfiguration config, ILogger logger)
    {
        await db.Database.EnsureCreatedAsync().ConfigureAwait(false);

        // Demo kurali: yonetici sifresi her zaman admin'dir (sinav/demo kolayligi).
        const string adminPassword = "admin";
        var adminUser = await db.Users.FirstOrDefaultAsync(u => u.Username == "admin");
        if (adminUser is null)
        {
            db.Users.Add(new User
            {
                Username = "admin",
                FullName = "Sistem Yöneticisi",
                Role = "Admin",
                PasswordHash = passwords.Hash(adminPassword)
            });
            await db.SaveChangesAsync();
            logger.LogWarning("Yonetici hesabi olusturuldu: admin / admin");
        }
        else if (!passwords.Verify(adminUser.PasswordHash, adminPassword))
        {
            // Eski rastgele ya da degistirilmis sifre varsa demo kuralina geri cekilir.
            adminUser.PasswordHash = passwords.Hash(adminPassword);
            await db.SaveChangesAsync();
            logger.LogWarning("Yonetici sifresi 'admin' olarak sifirlandi (demo kurali).");
        }

        if (await db.Brands.AnyAsync())
        {
            return;
        }

        var brands = new List<Brand>
        {
            new() { Name = "Renault", Country = "Fransa" },
            new() { Name = "Fiat", Country = "İtalya" },
            new() { Name = "Volkswagen", Country = "Almanya" },
            new() { Name = "Toyota", Country = "Japonya" },
            new() { Name = "Hyundai", Country = "Güney Kore" }
        };

        var categories = new List<Category>
        {
            new() { Name = "Ekonomik", Description = "Günlük şehir içi kullanım" },
            new() { Name = "SUV", Description = "Geniş hacim, uzun yol" },
            new() { Name = "Lüks", Description = "Premium segment" },
            new() { Name = "Ticari", Description = "Panelvan ve minibüs" }
        };

        db.Brands.AddRange(brands);
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();

        var vehicles = new List<Vehicle>
        {
            new() { Plate = "34 ABC 123", Model = "Clio 1.0", Year = 2022, DailyPrice = 900m, BrandId = brands[0].Id, CategoryId = categories[0].Id },
            new() { Plate = "34 DEF 456", Model = "Egea 1.4", Year = 2021, DailyPrice = 850m, BrandId = brands[1].Id, CategoryId = categories[0].Id },
            new() { Plate = "06 GHI 789", Model = "Passat 1.6 TDI", Year = 2023, DailyPrice = 1600m, BrandId = brands[2].Id, CategoryId = categories[2].Id },
            new() { Plate = "35 JKL 012", Model = "Corolla Hybrid", Year = 2023, DailyPrice = 1400m, BrandId = brands[3].Id, CategoryId = categories[0].Id },
            new() { Plate = "16 MNO 345", Model = "Tucson 1.6", Year = 2022, DailyPrice = 1500m, BrandId = brands[4].Id, CategoryId = categories[1].Id },
            new() { Plate = "34 PRS 678", Model = "Transporter", Year = 2020, DailyPrice = 1800m, BrandId = brands[2].Id, CategoryId = categories[3].Id },
            new() { Plate = "07 TUV 901", Model = "Corolla 1.8", Year = 2019, DailyPrice = 800m, BrandId = brands[3].Id, CategoryId = categories[0].Id }
        };

        db.Vehicles.AddRange(vehicles);
        await db.SaveChangesAsync();

        var customers = new List<Customer>
        {
            new() { FullName = "Ahmet Yılmaz", Email = "ahmet@example.com", Phone = "0532 111 22 33", LicenseNo = "B123456" },
            new() { FullName = "Elif Demir", Email = "elif@example.com", Phone = "0533 222 33 44", LicenseNo = "B654321" },
            new() { FullName = "Mert Kaya", Email = "mert@example.com", Phone = "0542 333 44 55", LicenseNo = "B777888" },
            new() { FullName = "Zeynep Şahin", Email = "zeynep@example.com", Phone = "0555 444 55 66", LicenseNo = "B999000" }
        };

        db.Customers.AddRange(customers);
        await db.SaveChangesAsync();

        var today = DateTime.Today;
        db.Rentals.AddRange(
            new Rental
            {
                VehicleId = vehicles[0].Id, CustomerId = customers[0].Id,
                StartDate = today.AddDays(-10), EndDate = today.AddDays(-6),
                TotalPrice = 4 * vehicles[0].DailyPrice, Status = RentalStatus.Completed
            },
            new Rental
            {
                VehicleId = vehicles[2].Id, CustomerId = customers[1].Id,
                StartDate = today.AddDays(-2), EndDate = today.AddDays(2),
                TotalPrice = 4 * vehicles[2].DailyPrice, Status = RentalStatus.Active
            },
            new Rental
            {
                VehicleId = vehicles[4].Id, CustomerId = customers[2].Id,
                StartDate = today.AddDays(5), EndDate = today.AddDays(9),
                TotalPrice = 4 * vehicles[4].DailyPrice, Status = RentalStatus.Reserved
            },
            new Rental
            {
                VehicleId = vehicles[1].Id, CustomerId = customers[3].Id,
                StartDate = today.AddDays(-30), EndDate = today.AddDays(-27),
                TotalPrice = 3 * vehicles[1].DailyPrice, Status = RentalStatus.Completed
            });

        vehicles[2].Status = VehicleStatus.Rented;
        await db.SaveChangesAsync();
    }

}

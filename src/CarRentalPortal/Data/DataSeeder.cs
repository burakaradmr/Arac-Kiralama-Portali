using CarRentalPortal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRentalPortal.Data;

public static class DataSeeder
{
    public const string AdminUsername = "admin";
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    /// <summary>
    /// İlk çalıştırmada ASP.NET Identity rollerini, yönetici hesabını ve örnek verileri oluşturur.
    /// Yönetici şifresi demo kuralı olarak her zaman "admin"dir.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, UserManager<AppUser> users, RoleManager<IdentityRole<int>> roles, IConfiguration config, ILogger logger)
    {
        foreach (var roleName in new[] { AdminRole, UserRole })
        {
            if (!await roles.RoleExistsAsync(roleName))
                await roles.CreateAsync(new IdentityRole<int> { Name = roleName });
        }

        // Yonetici sifresi: Seed:AdminPassword (ortam degiskeni: Seed__AdminPassword) verilmisse o,
        // verilmemisse demo kolayligi icin "admin" kullanilir.
        var adminPassword = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword)) adminPassword = "admin";
        var adminUser = await users.FindByNameAsync(AdminUsername);
        if (adminUser is null)
        {
            adminUser = new AppUser
            {
                UserName = AdminUsername,
                FullName = "Sistem Yöneticisi",
                Email = "admin@carrental.local",
                EmailConfirmed = true,
                IsActive = true
            };
            var createResult = await users.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
                throw new InvalidOperationException("Yonetici hesabi olusturulamadi: " +
                    string.Join("; ", createResult.Errors.Select(e => e.Description)));
            logger.LogWarning("Yonetici hesabi olusturuldu: {User}", AdminUsername);
        }
        else if (!await users.CheckPasswordAsync(adminUser, adminPassword))
        {
            // Eski rastgele ya da degistirilmis sifre varsa demo kuralina geri cekilir.
            var token = await users.GeneratePasswordResetTokenAsync(adminUser);
            var resetResult = await users.ResetPasswordAsync(adminUser, token, adminPassword);
            if (!resetResult.Succeeded)
                throw new InvalidOperationException("Yonetici sifresi sifirlanamadi: " +
                    string.Join("; ", resetResult.Errors.Select(e => e.Description)));
            logger.LogWarning("Yonetici sifresi yapilandirilan/varsayilan demo sifresine sifirlandi.");
        }

        if (!await users.IsInRoleAsync(adminUser, AdminRole))
            await users.AddToRoleAsync(adminUser, AdminRole);

        // Seed yarım kalmasın: relational sağlayıcıda tüm örnek veri tek transaction'da yazılır
        // (InMemory transaction desteklemez; orada doğrudan yazılır).
        var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        try
        {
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
            new() { Name = "Hyundai", Country = "Güney Kore" },
            new() { Name = "Ford", Country = "ABD" }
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
            new() { Plate = "34 ABC 123", Model = "Clio 1.0", Year = 2022, DailyPrice = 900m, BrandId = brands[0].Id, CategoryId = categories[0].Id, ImageUrl = "/img/cars/clio.jpg" },
            new() { Plate = "34 DEF 456", Model = "Egea 1.4", Year = 2021, DailyPrice = 850m, BrandId = brands[1].Id, CategoryId = categories[0].Id, ImageUrl = "/img/cars/egea.jpg" },
            new() { Plate = "06 GHI 789", Model = "Passat 1.6 TDI", Year = 2023, DailyPrice = 1600m, BrandId = brands[2].Id, CategoryId = categories[2].Id, ImageUrl = "/img/cars/passat.jpg" },
            new() { Plate = "35 JKL 012", Model = "Corolla Hybrid", Year = 2023, DailyPrice = 1400m, BrandId = brands[3].Id, CategoryId = categories[0].Id, ImageUrl = "/img/cars/corolla-hybrid.jpg" },
            new() { Plate = "16 MNO 345", Model = "Tucson 1.6", Year = 2022, DailyPrice = 1500m, BrandId = brands[4].Id, CategoryId = categories[1].Id, ImageUrl = "/img/cars/tucson.jpg" },
            new() { Plate = "34 PRS 678", Model = "Transporter", Year = 2020, DailyPrice = 1800m, BrandId = brands[2].Id, CategoryId = categories[3].Id, ImageUrl = "/img/cars/transporter.jpg" },
            new() { Plate = "07 TUV 901", Model = "Corolla 1.8", Year = 2019, DailyPrice = 800m, BrandId = brands[3].Id, CategoryId = categories[0].Id, ImageUrl = "/img/cars/corolla.jpg" },
            new() { Plate = "34 CRP 230", Model = "Courier Titanium", Year = 2023, DailyPrice = 1200m, BrandId = brands[5].Id, CategoryId = categories[3].Id, ImageUrl = "/img/cars/courier.jpg" }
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

            if (transaction is not null) await transaction.CommitAsync();
        }
        catch
        {
            if (transaction is not null) await transaction.RollbackAsync();
            throw;
        }
        finally
        {
            if (transaction is not null) await transaction.DisposeAsync();
        }
    }

}

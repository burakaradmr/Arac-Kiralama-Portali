using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CarRentalPortal.Data;

/// <summary>
/// Tasarım zamanı (dotnet ef) DbContext oluşturucu.
/// Migration üretmek için çalışan SQL Server'a ihtiyaç duyulmaz.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=CarRentalPortalDb;TrustServerCertificate=True")
            .Options;
        return new AppDbContext(options);
    }
}

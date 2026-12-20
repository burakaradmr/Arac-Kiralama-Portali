using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace CarRentalPortal.Data;

/// <summary>
/// Tasarım zamanı (dotnet ef) DbContext oluşturucu.
/// Bağlantı dizesi uygulamanın appsettings.json'ından (ConnectionStrings:DefaultConnection)
/// veya ortam değişkeninden (ConnectionStrings__DefaultConnection) okunur; böylece
/// "dotnet ef database update" LocalDB/SQLEXPRESS ayarıyla çalışır.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var basePath = Directory.GetCurrentDirectory();
        if (!File.Exists(Path.Combine(basePath, "appsettings.json")))
        {
            // Proje dizini dışından çalıştırıldıysa (ör. repo kökü) csproj'un yanını bul.
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "CarRentalPortal.csproj")))
                dir = dir.Parent;
            if (dir is not null) basePath = dir.FullName;
        }

        var config = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=CarRentalPortalDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new AppDbContext(options);
    }
}

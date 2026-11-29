# Şartname → Uygulama eşlemesi

| # | Zorunlu gereksinim | Nerede | Durum |
|---|---|---|---|
| 1 | Visual Studio 2022 uyumlu, .NET 7+ ASP.NET Core MVC | `CarRentalPortal.sln`, `CarRentalPortal.csproj` (net8.0) | ✅ |
| 2 | SQL Server (SQLite değil) | `Program.cs` → `UseSqlServer`, paket `Microsoft.EntityFrameworkCore.SqlServer` | ✅ |
| 3 | EF Core Code First + Migration | `Data/AppDbContext.cs`, `Migrations/20261129165428_InitialCreate.cs`, `db/01_create_database.sql` | ✅ |
| 4 | Repository Pattern | `Repositories/IRepository.cs`, `Repository.cs`, `IVehicleRepository`, `IRentalRepository`, `IBrandRepository`, `ICategoryRepository`, `ICustomerRepository`, `IUserRepository` | ✅ |
| 5 | Model / ViewModel ayrımı | `Models/*` (entity) ↔ `ViewModels/*` (Login, Dashboard, VehicleForm/List, RentalForm/List, Brand/Category/Customer form, Availability) | ✅ |
| 6 | Bootstrap 5 responsive yönetici paneli | `Views/Shared/_Layout.cshtml`, `wwwroot/lib/bootstrap`, `wwwroot/css/admin.css` (900px altı mobil menü) | ✅ |
| 7 | Cookie Authentication ile giriş | `Program.cs` (`AddAuthentication().AddCookie`), `Controllers/AccountController.cs` | ✅ |
| 8 | Girişsiz yönetim sayfalarına erişim engeli | Tüm yönetim controller'larında `[Authorize]`; testte 302 → `/Account/Login?ReturnUrl=…` | ✅ |
| 9 | Araç / marka / kategori / kiralama yönetim sayfaları | `VehiclesController`, `BrandsController`, `CategoriesController`, `RentalsController`, `CustomersController` + view'lar | ✅ |
| 10 | En az bir işlevsel AJAX işlemi | `admin.js` → `toggleVehicleStatus` (POST) ve `checkRentalAvailability` (GET); testte JSON döndü | ✅ |
| 11 | GitHub'a yüklenebilir düzen | `.gitignore`, sır yok, README, örnek ayar dosyası, yerel git deposu (push yapılmadı) | ✅ |
| 12 | 6 tablo + FK ilişkileri | `Users, Brands, Categories, Vehicles, Customers, Rentals`; FK'ler `OnDelete(Restrict)`, unique indeksler | ✅ |
| 13 | Rezervasyon tarih çakışma kontrolü | `RentalRepository.IsVehicleAvailableAsync` + formda AJAX + POST doğrulaması + `CK_Rentals_Dates` | ✅ |
| 14 | Dashboard istatistikleri | `DashboardController` + `DashboardViewModel` (araç/kiralama/müşteri/ciro, son kiralamalar, marka dağılımı) | ✅ |
| 15 | Şifreler hash'li | `Services/PasswordService` (`PasswordHasher`, PBKDF2-SHA512, 100k iterasyon) | ✅ |
| 16 | Connection string / gerçek şifre GitHub'a gitmiyor | `appsettings.json` LocalDB + Trusted_Connection (parolasız); admin şifresi `CRP_ADMIN_PASSWORD` ortam değişkeni | ✅ |
| 17 | `dotnet build` hatasız | Debug + Release: 0 hata, 0 uyarı | ✅ |
| 18 | Kurulum adımları belgeli | `README.md` bölüm 2–4 | ✅ |
| 19 | Gösterilebilir/sunulabilir | `docs/SUNUM-NOTLARI.md` (5 dk akış + soru-cevap) | ✅ |

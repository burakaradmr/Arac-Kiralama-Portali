# Sınav sunum notları

## 30 saniyelik özet
ASP.NET Core MVC (.NET 8) + SQL Server + EF Core Code First/Migration + Repository Pattern.
Cookie Authentication ile korunan Bootstrap 5 yönetim paneli: araç, marka, kategori, müşteri ve kiralama yönetimi;
iki AJAX işlemi (araç durum değiştirme + rezervasyon müsaitlik/fiyat sorgusu); çakışan rezervasyon DB + sunucu tarafında engellenir.

## Hocanın sorabileceği sorular ve cevaplar
1. **Repository Pattern nerede?** `Repositories/IRepository.cs` generic arayüz, `Repository.cs` EF Core implementasyonu; `IVehicleRepository` / `IRentalRepository` ek sorgular; controller'lar yalnız arayüzleri tanır (DI).
2. **Model ile ViewModel farkı?** `Models/` entity (tablo eşlemesi), `ViewModels/` ekran sözleşmesi + doğrulama kuralları. Örnek: `Vehicle` (entity) ↔ `VehicleFormViewModel` (Brands/Categories listeleri, DataAnnotations).
3. **Migration nasıl çalışıyor?** `dotnet ef migrations add InitialCreate` → `Migrations/…_InitialCreate.cs`; açılışta `Database.Migrate()`; alternatif olarak `db/01_create_database.sql` idempotent betik.
4. **Şifreler?** `PasswordHasher<User>` (PBKDF2-SHA512, 100k iterasyon, rastgele tuz). Düz metin yok. Şifre ortam değişkeninden gelir.
5. **Yetkisiz erişim nasıl engelleniyor?** Cookie auth + `[Authorize]`; girişsiz istek 302 → `/Account/Login?ReturnUrl=…`. Logout sonrası aynı sayfa yine login'e döner.
6. **AJAX nerede?** `wwwroot/js/admin.js`: `toggleVehicleStatus` (POST + antiforgery başlığı) ve `checkRentalAvailability` (GET JSON). Sayfa yenilenmez, yalnız ilgili DOM güncellenir.
7. **Çakışma kontrolü?** `RentalRepository.IsVehicleAvailableAsync`: `StartA < EndB && StartB < EndA`; iptal/tamamlanmış kayıtlar hariç. Hem formda (AJAX) hem POST sırasında çalışır; DB'de `CK_Rentals_Dates`.
8. **Neden SQL Server?** Şartname gereği; `Microsoft.EntityFrameworkCore.SqlServer`. `UseInMemory` yalnız otomatik testler için, varsayılan kapalı.

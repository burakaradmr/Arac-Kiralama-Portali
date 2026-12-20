# Sınav sunum notları

## 30 saniyelik özet
ASP.NET Core MVC (.NET 8) + SQL Server + EF Core Code First/Migration + Repository Pattern (hocanın generic düzeni) + AutoMapper.
**ASP.NET Core Identity** ile üyelik ve rol (Admin/User) yönetimi; **SB Admin 2** tabanlı Bootstrap yönetim paneli + **özel genel (müşteri) arayüz**: vitrin, araç detayı, AJAX müsaitlik/fiyat, kiralama talebi, "Rezervasyonlarım".
Üç AJAX ucu (durum anahtarı, admin müsaitlik, vitrin müsaitlik); çakışan rezervasyon tek `BookingService` kuralıyla AJAX + POST + DB CHECK'te engellenir. **SignalR** ile yönetici paneline canlı bildirim: yeni üye, yeni kiralama talebi, araç durumu.

## Hocanın sorabileceği sorular ve cevaplar
1. **Repository Pattern nerede?** `Repositories/GenericRepository<T>` (hocanın düzeniyle aynı: interface yok, `AddAsync/UpdateAsync/DeleteAsync` içinde `SaveChangesAsync`, `Where()` → `IQueryable`). Varlığa özel sorgular `VehicleRepository`, `RentalRepository`, `CustomerRepository` içinde. Controller'lar DbContext'i doğrudan kullanmaz.
2. **Model ile ViewModel farkı?** `Models/` entity (tablo eşlemesi), `ViewModels/` ekran sözleşmesi + doğrulama kuralları. Örnek: `Vehicle` ↔ `VehicleFormViewModel`; `Rental` ↔ `ReservationRowViewModel` / `ReservationFormViewModel`.
3. **AutoMapper nerede?** `Mapping/MapProfile.cs`: `CreateMap<Brand, BrandFormViewModel>().ReverseMap()` vb.; `Program.cs` → `AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly())`. Listeleme satırlarındaki marka/müşteri adları `ForMember ... MapFrom` ile eşlenir.
4. **Migration nasıl çalışıyor?** 3 migration: `InitialCreate` (6 tablo), `AddAspNetIdentity` (Identity tabloları + AppUser), `CustomerAccountLink` (`Customers.AppUserId` FK). Açılışta `Database.Migrate()`; alternatif `db/01_create_database.sql` idempotent betik.
5. **Şifreler?** ASP.NET Core Identity `PasswordHasher` (PBKDF2-HMAC-SHA512, 100k iterasyon, rastgele tuz). Demo kuralı: `admin/admin` her açılışta geçerli (README'de uyarı var). Gerçek kullanımda değiştirilmeli.
6. **Yetkisiz erişim nasıl engelleniyor?** Identity cookie + `[Authorize(Roles = "Admin")]` yönetim controller'larında; `[Authorize]` müşteri sayfalarında. Girişsiz istek 302 → `/Account/Login?ReturnUrl=…`; `User` rolü `/Vehicles` veya `/Users` isterse `/Account/AccessDenied`.
7. **Rol yönetimi nerede?** `/Users` (sadece Admin): `ToggleRole` (Admin ↔ User), `ToggleActive` (hesabı devre dışı bırak/aç). Ana `admin` hesabından Admin rolü alınamaz, devre dışı bırakılamaz. Devre dışı kullanıcı giriş yapamaz (`IsActive` kontrolü `AccountController.Login`'de).
8. **Genel arayüz nasıl ayrıldı?** Yönetim view'ları `_Layout` (SB Admin 2 sidebar) kullanır; müşteri/ziyaretçi sayfaları `_PublicLayout` (üst menü + footer) kullanır. `HomeController.Index`: Admin → `/Dashboard`, diğerleri → vitrin. `CatalogController` `[AllowAnonymous]`; `ReservationsController` `[Authorize]`.
9. **Kullanıcı hesabı ile müşteri kaydı nasıl bağlanıyor?** `Customers.AppUserId` (nullable FK → `AspNetUsers.Id`). İlk kiralama talebinde kullanıcının adı/e-postası ile bir `Customer` kaydı oluşturulur ve hesaba bağlanır; sonraki taleplerde telefon/ehliyet güncellenir. "Rezervasyonlarım" yalnızca bu `Customer`'ın kayıtlarını gösterir; başkasının kaydını iptal etme denemesi `Forbid()` → `AccessDenied`.
10. **AJAX nerede?** `wwwroot/js/admin.js`: `toggleVehicleStatus` (POST + antiforgery başlığı), `checkRentalAvailability` (GET JSON). `wwwroot/js/public.js`: vitrin/detay/talep sayfasında `/Catalog/CheckAvailability` ile müsaitlik + tutar; müsait değilse form butonu devre dışı. Sayfa yenilenmez.
11. **Çakışma kontrolü?** `RentalRepository.IsVehicleAvailableAsync`: `StartA < EndB && StartB < EndA` (iptal/tamamlanmış hariç). Kural `BookingService.CheckAsync` içinde tek yerde: geçmiş tarih + tarih sırası + bakımdaki araç + çakışma. Admin AJAX'ı, admin POST'u, vitrin AJAX'ı ve müşteri talebi aynı servisi çağırır; DB'de `CK_Rentals_Dates`.
12. **SignalR nasıl çalışıyor?** `Hubs/NotificationHub.cs` `[Authorize(Roles = "Admin")]`; yönetici bağlanınca `admins` grubuna eklenir ve `init` ile son 25 bildirim + okunmamış sayısı gelir. `NotificationPublisher` bildirimi `NotificationFeed`'e (singleton, bellek içi) ekler ve `Clients.Group("admins")`'e `notification` event'i yollar. Tetikleyiciler: kayıt, müşteri kiralama talebi, admin kiralama/iptal, araç durumu. İstemci: yerel `signalr.min.js` (v8.0.7) + `notifications.js`; topbar'da çan + rozet + toast.
13. **Neden iki farklı Bootstrap layout?** Yönetim paneli SB Admin 2 (sidebar/accordion, MIT lisansı korunur); müşteri tarafı özgün `public.css` ile koyu lacivert hero, kart ızgarası ve iki sütun detay düzeni. İkisi de aynı Bootstrap 4.6 varlıklarını kullanır, ek şablon indirilmedi.
14. **Görseller?** `Vehicles.ImageUrl`; seed'de 7 araç için `wwwroot/img/cars/*.svg` yerel illüstrasyonlar atanır. Görsel yoksa kart araç ikonlu yer tutucu gösterir; panelden URL girilebilir. Dosya yükleme kapsam dışı.
15. **Neden SQL Server?** Şartname gereği; `Microsoft.EntityFrameworkCore.SqlServer`. `UseInMemory` yalnız test/demo içindir, varsayılan `false`.
16. **Veritabanı ekranı?** `/Database` (Admin): salt okunur tablo listesi + satır sayıları + migration geçmişi; yalnız `sys.tables`'tan doğrulanan tablo adı `TOP 50` okunur, bağlantı dizesi/şifre gösterilmez. InMemory modunda 500 yerine açıklayıcı bilgi gösterir.

## Zayıf noktalar (dürüst ol)
- Gerçek SQL Server'da bu makinede test edilmedi; InMemory ile uçtan uca doğrulandı (40/40 kontrol). Windows'ta LocalDB ile `scripts/verify-sqlserver.ps1` + test planı.
- SignalR bildirim listesi bellek içi (tek sunucu, restart'ta sıfırlanır).
- Demo admin şifresi her açılışta `admin`'e döner (bilinçli sınav kuralı).

# Kod Rehberi

Tek bakışta: bir isteğin izlediği yol, controller'lar, servis/repository'ler ve "hoca şunu sorarsa hangi dosyayı açarım".
Tüm yollar `src/CarRentalPortal/` altındadır. Satır numaraları mevcut koddadır.

## 1. Bir istek nasıl akıyor?

Ortak hat (`Program.cs:115-148`): `UseForwardedHeaders` → `UseStaticFiles` → `UseRouting` → `UseRateLimiter` → `UseAuthentication` → `UseAuthorization` → rota `{controller=Home}/{action=Index}/{id?}`.

### GET /Catalog/Details/4 (vitrin araç detayı, herkese açık)

1. Rota: `Catalog` controller, `Details` action, `id = 4`.
2. Yetki: `CatalogController` sınıfında `[AllowAnonymous]` (`Controllers/CatalogController.cs:13`); giriş yapmadan da açılır.
3. `CatalogController.Details(id, start, end)` (`CatalogController.cs:88`) → `VehicleRepository.GetDetailsAsync(4)` (`Repositories/VehicleRepository.cs:28`, `AsNoTracking` + `Include(Brand/Category)`); araç yoksa `NotFound()`.
4. `ReservationFormViewModel` kurulur (`ViewModels/PublicViewModels.cs:43`): `VehicleId`, varsayılan tarihler bugün → +3 gün.
5. `BuildAsync` (`CatalogController.cs:111`) → `BookingService.CheckAsync(4, start, end)` (`Services/BookingService.cs:25`) → `BookingCheck(Ok, Message, Days, TotalPrice, Field)`.
6. `IMapper.Map<VehicleRowViewModel>` (`Mapping/MapProfile.cs:20`) → `ReservationCreateViewModel` (`Vehicle`, `Form`, `Available`, `Days`, `TotalPrice`).
7. `View()` → `Views/Catalog/Details.cshtml` (`@model ReservationCreateViewModel`, `Layout = "_PublicLayout"`).
8. Sayfada tarih değişince `wwwroot/js/public.js` → `GET /Catalog/CheckAvailability?id=4&start&end` → `CatalogController.CheckAvailability` (`CatalogController.cs:105`) → `BookingService.CheckAsync` → `Json({available, days, totalPrice, message})`.

### POST /Reservations/Create (müşteri kiralama talebi)

Form: `Views/Catalog/Details.cshtml:70` veya `Views/Reservations/Create.cshtml:49` (`id="rentalForm"`, alan adları `Form.StartDate` vb.).

1. Sınıf `[Authorize]` (`Controllers/ReservationsController.cs:14`): cookie (`CarRentalPortal.Auth`) yoksa 302 → `/Account/Login?ReturnUrl=…`.
2. `[ValidateAntiForgeryToken]` doğrulanır; gövde `ReservationCreateViewModel`'e bağlanır (`wrap.Form`), `DataAnnotations` hataları `ModelState`'e düşer.
3. `ReservationsController.Create` (`ReservationsController.cs:74`): `UserManager.GetUserAsync(User)`; kullanıcı yoksa `Challenge()`.
4. `VehicleRepository.GetDetailsAsync(form.VehicleId)` → araç yoksa `NotFound()`.
5. `BookingService.CheckAsync` → geçmiş tarih / tarih sırası / 365 gün / bakım / çakışma reddi `ModelState.AddModelError("Form." + Field, …)` ile forma yansır.
6. `ModelState` geçersizse `BuildAsync` ile aynı view döner.
7. Müşteri kaydı (`ReservationsController.cs:97`): `CustomerRepository.Where(c => c.AppUserId == user.Id)` → yoksa `AddAsync` (ilk talepte hesaba bağlı `Customer` oluşur), varsa telefon/ehliyet güncellenip `UpdateAsync`.
8. `Rental { Status = Reserved, TotalPrice = check.TotalPrice }` → `RentalRepository.AddAsync` → `GenericRepository.AddAsync` içinde `SaveChangesAsync` (`Repositories/GenericRepository.cs:33`).
9. Başlangıç tarihi bugün ya da önceyse araç `Rented` yapılır (`VehicleRepository.UpdateAsync`).
10. `NotificationPublisher.PublishAsync("Yeni kiralama talebi", …)` (`Services/NotificationPublisher.cs:20`): `NotificationFeed.Add` + `Clients.Group("admins").SendAsync("notification")`.
11. `TempData["Success"]` → `RedirectToAction(Index)` → 302 `/Reservations`.

### POST /Vehicles/ToggleStatus/{id} (admin AJAX, sayfa yenilenmez)

1. Tarayıcı: `wwwroot/js/admin.js:9` `toggleVehicleStatus(el, id)` → `fetch` POST + `RequestVerificationToken` başlığı.
2. Yetki: sınıf `[Authorize(Roles = "Admin")]` (`Controllers/VehiclesController.cs:11`); `User` rolü → `/Account/AccessDenied`, giriş yok → `/Account/Login`. Antiforgery token'ı geçersizse istek reddedilir.
3. `VehiclesController.ToggleStatus(id)` (`VehiclesController.cs:148`) → `VehicleRepository.GetByIdAsync(id)` (`GenericRepository.FindAsync`); araç yoksa `Json({ok:false})`.
4. Durum: `Available ↔ Maintenance`; `Rented` araç değiştirilmez, `ok:false` + "Kirada olan aracın durumu kiralama ekranından değişir." döner.
5. `VehicleRepository.UpdateAsync(v)` → `GenericRepository.UpdateAsync` içinde `SaveChangesAsync`.
6. `NotificationPublisher.PublishAsync("Araç durumu değişti", "{Plaka} → {Durum}", "/Vehicles", "vehicle")`.
7. `Json({ok, status, statusText, message})` → `admin.js` rozeti (`#status-{id}`) ve anahtarı (`#switch-{id}`) günceller.

## 2. Controller'lar

| Controller | Yetki | Action'lar (kısa) |
|---|---|---|
| `AccountController` | Sınıf niteliği yok; `Login`/`Register`/`AccessDenied` `[AllowAnonymous]`, `Logout` `[Authorize]` | `Login` GET/POST (`PasswordSignInAsync`, lockout, yalnız yerel `ReturnUrl`), `Register` GET/POST (`User` rolü, "Yeni üye" bildirimi, otomatik giriş), `Logout`, `AccessDenied` |
| `BrandsController` | `[Authorize(Roles = "Admin")]` | `Index`, `Create` GET/POST, `Edit` GET/POST, `Delete` POST; ad tekrarı kontrolü, bağlı aracı olan marka silinmez |
| `CategoriesController` | `[Authorize(Roles = "Admin")]` | `Index`, `Create` GET/POST, `Edit` GET/POST, `Delete` POST; markayla aynı desen, bağlı araç varsa silmez |
| `CatalogController` | `[AllowAnonymous]` | `Index` (marka/kategori/metin/tarih filtresi, müsaitler önce), `Details`, `CheckAvailability` GET (JSON) |
| `CustomersController` | `[Authorize(Roles = "Admin")]` | `Index` (arama + kiralama sayıları), `Create` GET/POST, `Edit` GET/POST, `Delete` POST; kiralaması olan müşteri silinmez |
| `DashboardController` | `[Authorize(Roles = "Admin")]` | `Index` (araç/müşteri/kiralama sayıları, gelir, son 6 kiralama, marka istatistiği) |
| `DatabaseController` | `[Authorize(Roles = "Admin")]` | `Index` (tablo listesi + migration geçmişi; `UseInMemory` ise açıklayıcı sayfa), `Table(name)` (en fazla 50 satır) |
| `HomeController` | Nitelik yok (anonim erişilir) | `Index` (Admin → `/Dashboard`, diğerleri vitrin), `Error` |
| `RentalsController` | `[Authorize(Roles = "Admin")]` | `Index` (arama/durum), `Create` GET/POST, `Edit` GET/POST, `Cancel` POST, `Delete` POST, `CheckAvailability` GET (JSON); tutar sunucuda `gün × günlük fiyat`; `SyncVehicleStatusAsync` araç durumunu senkronlar |
| `ReservationsController` | `[Authorize]` | `Index` ("Rezervasyonlarım"), `Create` GET/POST, `Cancel` POST (yalnız kendi kaydı, yalnız `Reserved`) |
| `UsersController` | `[Authorize(Roles = "Admin")]` | `Index`, `ToggleRole` POST (Admin ↔ User; ana `admin`'in Admin rolü alınamaz), `ToggleActive` POST (etkin/devre dışı; ana `admin` korunur); ikisi de `SecurityStamp` günceller |
| `VehiclesController` | `[Authorize(Roles = "Admin")]` | `Index` (arama/marka/durum), `Create` GET/POST (plaka büyük harf + tekrar kontrolü), `Edit` GET/POST, `Delete` POST (kiralaması varsa silmez), `ToggleStatus` POST (AJAX JSON) |

Yönetim view'ları `_Layout` (SB Admin 2), genel arayüz `_PublicLayout` kullanır (`Views/_ViewStart.cshtml`).

## 3. Services ve Repositories

### Services

| Dosya | Sorumluluk | Kim çağırıyor |
|---|---|---|
| `Services/BookingService.cs` | Kiralanabilirlik kuralının tek kaynağı: araç var mı, `End > Start`, geçmiş tarih, en çok 365 gün, bakım, çakışma; `BookingCheck` döner | `CatalogController` (`BuildAsync`, `CheckAvailability`), `ReservationsController` (`Create` POST, `BuildAsync`), `RentalsController` (`ValidateRentalAsync`, `CheckAvailability`) |
| `Services/DatabaseInfoService.cs` | `/Database` için salt okunur okuma: tabloyu `sys.tables` ile doğrular, `TOP 50` satır; `PasswordHash`, `SecurityStamp` gibi Identity sütunlarını maskeler | `DatabaseController` (`Index`, `Table`) |
| `Services/NotificationFeed.cs` | Singleton; son 25 bildirim + okunmamış sayısı bellekte (`Add`, `Snapshot`, `MarkAllRead`) | `NotificationPublisher` (`Add`), `NotificationHub` (`Snapshot`, `MarkAllRead`) |
| `Services/NotificationPublisher.cs` | Bildirimi feed'e ekler, `admins` grubuna `notification` olayı yollar; SignalR hatası ana işlemi bozmaz (loglanır) | `AccountController.Register`, `ReservationsController.Create/Cancel`, `RentalsController.Create/Cancel`, `VehiclesController.ToggleStatus` |

### Repositories

Ortak taban `Repositories/GenericRepository.cs`: `GetAllAsync`, `GetByIdAsync` (`FindAsync`), `AddAsync`/`UpdateAsync`/`DeleteAsync` (her biri kendi içinde `SaveChangesAsync` çağırır), `Where` → `IQueryable`. Arayüz yok.

| Dosya | Sorumluluk | Kim çağırıyor |
|---|---|---|
| `Repositories/VehicleRepository.cs` | `SearchAsync` (plaka/model, marka, durum), `GetDetailsAsync` (Brand + Category), `CountAsync` | `Home`, `Catalog`, `Vehicles`, `Rentals`, `Reservations`, `Brands`, `Categories`, `Dashboard` controller'ları; `BookingService` |
| `Repositories/RentalRepository.cs` | `IsVehicleAvailableAsync` (iptal/tamamlanan hariç, `StartA < EndB && StartB < EndA`), `SearchAsync`, `GetDetailsAsync`, `GetByCustomerAsync`, `TotalRevenueAsync`, `CountAsync` | `Rentals`, `Reservations`, `Catalog`, `Customers`, `Dashboard` controller'ları; `BookingService` |
| `Repositories/CustomerRepository.cs` | `GetByAppUserIdAsync` (üyelik hesabına bağlı müşteri) | `ReservationsController.Index` |
| `Repositories/BrandRepository.cs`, `Repositories/CategoryRepository.cs` | Yalnız `GenericRepository` kalıtımı, ek metot yok | `BrandRepository`: `Brands`, `Vehicles`, `Catalog`, `Home`; `CategoryRepository`: `Categories`, `Vehicles`, `Catalog`, `Home` |

### Data, Hub, Mapping (kısa)

- `Data/AppDbContext.cs` — `IdentityDbContext<AppUser, IdentityRole<int>, int>`; 5 `DbSet`, unique indeksler, `Restrict` FK'lar, `CK_Rentals_Dates`, `CK_Rentals_Total`, `Customers.AppUserId` ilişkisi.
- `Data/DataSeeder.cs` — rolleri, `admin` hesabını ve örnek veriyi oluşturur; SQL Server'da örnek veri tek transaction'da yazılır.
- `Data/AppDbContextFactory.cs` — `dotnet ef` komutları için tasarım zamanı `AppDbContext`.
- `Hubs/NotificationHub.cs` — `[Authorize(Roles = "Admin")]`, `/notificationHub`; bağlanan yöneticiyi `admins` grubuna ekler ve `init` ile son bildirimleri + okunmamış sayısını yollar; `Recent`, `MarkAllRead`.
- `Mapping/MapProfile.cs` — `CreateMap<Entity, FormViewModel>().ReverseMap()` ve satır eşlemeleri (`VehicleRowViewModel`, `ReservationRowViewModel`, `RentalRowViewModel`).

## 4. Hoca bunu sorarsa hangi dosyayı açarım?

| # | Soru | Açılacak dosya(lar) |
|---|---|---|
| 1 | Repository Pattern nerede? | `Repositories/GenericRepository.cs`; özel sorgular `Repositories/VehicleRepository.cs`, `Repositories/RentalRepository.cs` |
| 2 | Entity ile ViewModel farkı? | `Models/Vehicle.cs` ↔ `ViewModels/VehicleViewModels.cs`; `Models/Rental.cs` ↔ `ViewModels/PublicViewModels.cs` |
| 3 | AutoMapper nerede? | `Mapping/MapProfile.cs`; kayıt `Program.cs:111` |
| 4 | Migration nasıl çalışıyor? | `Migrations/`; açılışta `Program.cs:169` `MigrateAsync` (InMemory'de `EnsureCreatedAsync`, `Program.cs:164`); `Data/AppDbContextFactory.cs` |
| 5 | Şifreler nasıl saklanıyor, hesap kilidi? | `Program.cs:40-54` (Identity: 10 hatalı deneme / 5 dk), `Controllers/AccountController.cs:51` (`PasswordSignInAsync`) |
| 6 | Yetkisiz erişim nasıl engelleniyor? | Controller'lardaki `[Authorize]` / `[Authorize(Roles = "Admin")]`; `Program.cs:60-71` (cookie, `LoginPath`, `AccessDeniedPath`) |
| 7 | Rol yönetimi nerede? | `Controllers/UsersController.cs:55` (`ToggleRole`), `:89` (`ToggleActive`); `Program.cs:57` (`SecurityStampValidator` 1 dk) |
| 8 | Çakışma kontrolü nerede? | `Services/BookingService.cs:25` (`CheckAsync`), `Repositories/RentalRepository.cs:15` (`IsVehicleAvailableAsync`) |
| 9 | AJAX nerede? | `wwwroot/js/admin.js` (`toggleVehicleStatus`, `checkRentalAvailability`), `wwwroot/js/public.js`; uçlar `VehiclesController.ToggleStatus`, `RentalsController.CheckAvailability`, `CatalogController.CheckAvailability` |
| 10 | SignalR nasıl çalışıyor? | `Hubs/NotificationHub.cs`, `Services/NotificationPublisher.cs`, `Services/NotificationFeed.cs`, `wwwroot/js/notifications.js` |
| 11 | Veritabanı ekranı nasıl? | `Controllers/DatabaseController.cs`, `Services/DatabaseInfoService.cs` |
| 12 | Kullanıcı hesabı müşteri kaydına nasıl bağlanıyor? | `Controllers/ReservationsController.cs:97`, `Repositories/CustomerRepository.cs:14`, `Data/AppDbContext.cs:50` |
| 13 | Kiralama sonrası araç durumu nasıl değişiyor? | `Controllers/RentalsController.cs:186` (`SyncVehicleStatusAsync`), `:206` (`RefreshVehicleAvailabilityAsync`) |
| 14 | Örnek veri / açılış nerede? | `Data/DataSeeder.cs`, `Program.cs:152-180` |

Satır numaraları yönlendirme içindir; metod adlarıyla aramak daha garantidir.

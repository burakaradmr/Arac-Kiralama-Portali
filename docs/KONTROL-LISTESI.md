# Şartname → Uygulama eşlemesi

## Ara sınav maddeleri

| # | Zorunlu gereksinim | Nerede | Durum |
|---|---|---|---|
| 1 | Visual Studio 2022 uyumlu, .NET 7+ ASP.NET Core MVC | `CarRentalPortal.sln`, `CarRentalPortal.csproj` (net8.0) | ✅ |
| 2 | SQL Server (SQLite değil) | `Program.cs` → `UseSqlServer`, paket `Microsoft.EntityFrameworkCore.SqlServer` | ✅ |
| 3 | EF Core Code First + Migration | `Migrations/` (InitialCreate, AddAspNetIdentity, CustomerAccountLink), `db/01_create_database.sql` | ✅ |
| 4 | Repository Pattern | `Repositories/GenericRepository.cs` + `VehicleRepository`, `RentalRepository`, `BrandRepository`, `CategoryRepository`, `CustomerRepository` (hocanın düzeni: interface yok) | ✅ |
| 5 | Model / ViewModel ayrımı | `Models/*` ↔ `ViewModels/*` | ✅ |
| 6 | Bootstrap responsive yönetici paneli | `Views/Shared/_Layout.cshtml` + SB Admin 2 (Bootstrap 4.6) | ✅ |
| 7 | Cookie Authentication ile giriş | ASP.NET Core Identity + cookie (`Program.cs`: `AddIdentity`, `ConfigureApplicationCookie`) | ✅ |
| 8 | Girişsiz yönetim sayfalarına erişim engeli | `[Authorize(Roles = "Admin")]`; testte 302 → `/Account/Login?ReturnUrl=…` | ✅ |
| 9 | Araç / marka / kategori / kiralama yönetim sayfaları | `VehiclesController`, `BrandsController`, `CategoriesController`, `RentalsController`, `CustomersController` | ✅ |
| 10 | En az bir işlevsel AJAX işlemi | `admin.js` (durum anahtarı POST + müsaitlik GET), `public.js` (vitrin müsaitlik GET) | ✅ |
| 11 | GitHub'a yüklenebilir düzen | tek repo `burakaradmr/Arac-Kiralama-Portali`, `.gitignore`, sır yok (LocalDB Trusted_Connection; `docker-compose.sqlserver.yml` içindeki `sa` şifresi yalnız yerel demo içindir), README | ✅ |
| 12 | 6 tablo + FK ilişkileri | İş tabloları: `Brands, Categories, Vehicles, Customers, Rentals`; Identity: `AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetUserClaims, AspNetUserLogins, AspNetUserTokens, AspNetRoleClaims` (toplam 12 tablo) + FK ilişkileri | ✅ |
| 13 | Rezervasyon tarih çakışma kontrolü | `BookingService` + `RentalRepository.IsVehicleAvailableAsync` + `CK_Rentals_Dates` | ✅ |
| 14 | Dashboard istatistikleri | `DashboardController` + `DashboardViewModel` | ✅ |
| 15 | Şifreler hash'li | ASP.NET Core Identity `PasswordHasher` (PBKDF2-SHA512) | ✅ |
| 16 | Connection string / gerçek şifre GitHub'a gitmiyor | LocalDB + Trusted_Connection; demo `admin/admin` bilinçli (README'de belgeli) | ✅ |
| 17 | `dotnet build` hatasız | Debug + Release: 0 hata, 0 uyarı | ✅ |
| 18 | Kurulum adımları belgeli | `README.md` bölüm 2–4 | ✅ |
| 19 | Gösterilebilir/sunulabilir | `docs/SUNUM-NOTLARI.md`, `docs/DEMO-5DK.md` | ✅ |

## Final maddeleri

| # | Final gereksinimi | Nerede | Durum |
|---|---|---|---|
| 20 | Kullanıcı arayüzünün tasarımı (genel/müşteri tarafı) | `Views/Shared/_PublicLayout.cshtml`, `Views/Home/Index.cshtml`, `wwwroot/css/public.css`, `wwwroot/img/cars/*.svg` | ✅ |
| 21 | Kullanıcı sayfalarının kodlanması (araç vitrini/detay, kayıt, giriş, kiralama talebi, rezervasyonlarım) | `CatalogController` + `Views/Catalog/*`; `ReservationsController` + `Views/Reservations/*`; `AccountController` + `Views/Account/*` | ✅ |
| 22 | ASP.NET Identity üyelik sistemi | `Models/AppUser.cs`, `AppDbContext : IdentityDbContext<AppUser, IdentityRole<int>, int>`, `Program.cs` | ✅ |
| 23 | Rol (yetki) yönetimi — Admin/User, `[Authorize(Roles)]`, rol atama ekranı | `UsersController` + `Views/Users/Index.cshtml` (`ToggleRole`, `ToggleActive`); tüm yönetim controller'ları `Admin` rolünde | ✅ |
| 24 | Yönetici panelinde SignalR (canlı bildirim + sayaç) | `Hubs/NotificationHub.cs`, `Services/NotificationFeed.cs`, `Services/NotificationPublisher.cs`, `wwwroot/js/notifications.js`, `_Layout` çan menüsü | ✅ |
| 25 | GitHub kodlarının güncellenmesi | `master` dalı `origin` ile eşitlendi; son commit'ler push edildi (tek repo) | ✅ |
| 26 | 5 dakikayı geçmeyen YouTube tanıtım videosu | `~/arac-kiralama-tanitim-2dk.mp4` (1:48, 1080p, sesli+altyazılı) ve `~/arac-kiralama-sessiz.mp4` (ses kaydı için) hazır; sıra Burak'ın ses kaydı + YouTube yüklemesinde | ⏳ |

## Henüz doğrulanmayan / sınırlar

- **Gerçek SQL Server'da çalıştırma:** bu makinede SQL Server yok; migration DDL'i üretildi, uygulama InMemory ile uçtan uca test edildi. Windows'ta `docs/SQLSERVER-TEST-PLANI.md` uygulanıp sonuçlar işaretlenmeli.
- SignalR bildirim listesi bellek içi (restart'ta sıfırlanır), okunmamış sayacı yöneticiler arasında ortaktır — demo kapsamı.
- Görsel yükleme URL ile; seed'de yerel SVG illüstrasyonlar var.
- E-posta doğrulama / şifre sıfırlama yok; e-posta benzersizliği zorunlu değil.
- Demo yönetici şifresi `Seed__AdminPassword` ayarlanmazsa `admin`'dir (her açılışta bu değere çekilir); herkese açık yayında ayarlanmalı.
- Eşzamanlı iki rezervasyon POST'u için DB düzeyinde dışlayıcı kısıt/transaction yok; normal akışta `BookingService` kontrolü yeterlidir.
- `X-Forwarded-*` tüm kaynaklardan kabul edilir (tünel uyumu); IP başına giriş hız sınırı sahte başlıkla atlatılabilir.

## Güvenlik notları (final turda eklenenler)

- 10 başarısız girişten sonra 5 dk Identity lockout; login/register POST'a IP başına 5/dk hız sınırı (429).
- Rol/hesap etkinliği değişince `SecurityStamp` güncellenir; doğrulama aralığı 1 dk → açık oturum en geç 1 dakikada düşer.
- Kiralama formunda müşteri/araç varlığı doğrulanır; `Edit`'te geçersiz araç 404 (0 ₺ fiyat oluşmaz); plaka tekrarı büyük/küçük harf duyarsız ve null-güvenli; süre üst sınırı 365 gün.
- Araç durumu (`Available/Rented`) kiralama ekleme/düzenleme/iptal/silmede `SyncVehicleStatusAsync` ile etkin kiralamalara göre güncellenir (bakımdaki araca dokunulmaz); admin araç anahtarı sunucu reddinde eski hâline döner.
- `/Database` gezgini `TOP 50` satır okur ve Identity sır kolonlarını (`PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`, `AuthenticatorKey`, token değerleri) maskeler.
- `notifications.js` bildirim listesini DOM API ile kurar (textContent + yalnız uygulama içi göreli `href`); "Tümünü okundu say" tüm açık admin sekmelerine yayılır.
- `EnsureCreated` yalnız InMemory'de, SQL Server'da yalnız `MigrateAsync` çalışır; `Seed:AdminPassword` ayarı artık gerçekten okunur.

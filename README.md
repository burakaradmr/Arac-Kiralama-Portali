# Araç Kiralama Portalı

**Ders:** İnternet Programcılığı I proje ödevi

ASP.NET Core MVC (.NET 8) + SQL Server + EF Core (Code First & Migration) + Repository Pattern + **ASP.NET Core Identity (rol yönetimi)** + Bootstrap yönetici paneli + **genel (müşteri) arayüz** + **SignalR canlı bildirimler**.

**Canlı demo:** https://kirala.burakkarademir.dev

---

## Ekran Görüntüleri

![Ana sayfa](docs/screenshot/01-ana-sayfa.jpg)

| Araç vitrini | Filtreli vitrin (arama + tarih) |
|---|---|
| ![Araç vitrini](docs/screenshot/02-arac-vitrini.jpg) | ![Filtreli vitrin](docs/screenshot/03-vitrin-filtre.jpg) |

| Araç detayı — AJAX müsaitlik + toplam tutar | Yönetim paneli — KPI + SignalR çanı |
|---|---|
| ![Araç detayı](docs/screenshot/04-arac-detayi.jpg) | ![Yönetim paneli](docs/screenshot/07-yonetim-paneli.jpg) |

| Araç yönetimi (durum anahtarı) | Kullanıcılar ve roller |
|---|---|
| ![Araç yönetimi](docs/screenshot/08-arac-yonetimi.jpg) | ![Kullanıcılar ve roller](docs/screenshot/09-kullanicilar-roller.jpg) |

| Giriş | Kayıt |
|---|---|
| ![Giriş](docs/screenshot/05-giris.jpg) | ![Kayıt](docs/screenshot/06-kayit.jpg) |

---

## 1. Gereksinimler

| Bileşen | Sürüm |
|---|---|
| Visual Studio 2022 | 17.8+ (.NET 8 desteği) |
| .NET SDK | 8.0 |
| SQL Server | LocalDB (VS ile gelir) veya SQL Server 2019/2022 / Express |
| EF Core araçları | `dotnet tool install --global dotnet-ef --version 8.0.11` |

## 2. Hızlı başlangıç (Visual Studio 2022)

1. `CarRentalPortal.sln` dosyasını aç.
2. `src/CarRentalPortal/appsettings.json` içindeki bağlantı dizesi varsayılan olarak **LocalDB**'dir:
   ```
   Server=(localdb)\MSSQLLocalDB;Database=CarRentalPortalDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
   ```
3. **F5**. Uygulama açılışta `Database.Migrate()` çağırır, veritabanını ve tabloları kendisi oluşturur, örnek verileri ekler.
4. Ana sayfa `/` açılır (genel vitrin). Yönetim paneli: `/Dashboard`.

### Giriş bilgileri

- **Yönetici:** kullanıcı adı `admin`, şifre `admin` (demo/sınav kolaylığı için sabittir).
  - Giriş sonrası `/Dashboard`'a yönlenir.
  - Seeder her açılışta `admin` hesabını `Admin` rolünde tutar ve şifreyi `Seed:AdminPassword` ayarına (ortam değişkeni: `Seed__AdminPassword`) çeker; ayar boşsa demo kolaylığı için `admin` kullanılır. Herkese açık yayında `Seed__AdminPassword` mutlaka ayarlanmalıdır.
- **Müşteri:** `/Account/Register` ile kayıt olur; `User` rolüyle oturum açar, genel arayüzde araçlara bakar ve kiralama talebi gönderir.
- Şifreler ASP.NET Core Identity `PasswordHasher` ile hash'lenir (PBKDF2-HMAC-SHA512, 100k iterasyon + rastgele tuz); düz metin yoktur.
- Kimlik doğrulama **ASP.NET Core Identity** + cookie (`CarRentalPortal.Auth`) üzerinden yürür; standart Identity tabloları kullanılır (`AspNetUsers`, `AspNetRoles`, …).

## 2.1. Docker / Coolify (InMemory demo)

`Dockerfile` + `docker-compose.yml` repo ile gelir: `docker compose up -d --build` → http://127.0.0.1:5400 (yalnız sunucu içi). Compose `UseInMemory=true` ile çalışır; konteyner yeniden başlayınca örnek veriler baştan yüklenir. Kalıcı veri için `UseInMemory=false` ve SQL Server bağlantı dizesi ortam değişkeniyle verilir. Herkese açık yayında `Seed__AdminPassword` ortam değişkenini de ayarlayın.

## 3. Komut satırı ile çalıştırma

```bash
dotnet restore
dotnet build                        # 0 hata / 0 uyarı
dotnet ef database update -p src/CarRentalPortal   # (opsiyonel) migration'ı elle uygula
dotnet run --project src/CarRentalPortal
```

SQL Server Express / tam sürüm kullanacaksanız bağlantı dizesini değiştirin:

```json
"DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=CarRentalPortalDb;Trusted_Connection=True;TrustServerCertificate=True"
```

LocalDB yoksa Docker ile:
```bash
docker compose -f docker-compose.sqlserver.yml up -d
# appsettings.json: Server=localhost,1433;Database=CarRentalPortalDb;User Id=sa;Password=***;TrustServerCertificate=True
```

### 3.1. Veritabanını görme (LocalDB)

- **SSMS:** Server `(localdb)\MSSQLLocalDB` · Windows Authentication → Databases → CarRentalPortalDb → Tables → sağ tık → *Select Top 1000 Rows*
- **Visual Studio:** View → SQL Server Object Explorer → aynı yol → *View Data*
- **Terminal:** `sqlcmd -S "(localdb)\MSSQLLocalDB" -d CarRentalPortalDb -Q "SELECT * FROM Vehicles"`
- **Uygulama içi:** `/Database` (admin girişi) — salt okunur tablo gezgini (InMemory demo modunda açıklayıcı bilgi gösterir)

## 4. Veritabanı ilk kurulumu

- **Otomatik:** uygulama açılışta `Migrate()` + seed çalıştırır.
- **Elle (SSMS):** `db/01_create_database.sql` betiği idempotenttir; `sqlcmd -S . -i db/01_create_database.sql` ile de uygulanabilir.
- **Migration eklemek:** `dotnet ef migrations add <Ad> -p src/CarRentalPortal` → `dotnet ef database update`.
- **Mevcut 3 migration:** `InitialCreate`, `AddAspNetIdentity`, `CustomerAccountLink`.

### Tablolar ve ilişkiler

| Tablo | Alanlar (özet) | İlişki |
|---|---|---|
| `AspNetUsers` (+ `AspNetRoles`, `AspNetUserRoles`, …) | Identity hesabı; ek alanlar: `FullName`, `IsActive`, `CreatedAt` | Rol: Admin / User |
| `Brands` | Name (unique), Country | 1→N Vehicles |
| `Categories` | Name (unique), Description | 1→N Vehicles |
| `Vehicles` | Plate (unique), Model, Year, DailyPrice, Status, ImageUrl | BrandId, CategoryId (FK, Restrict) |
| `Customers` | FullName, Email, Phone, LicenseNo, **AppUserId** (üyelik hesabı, opsiyonel) | 1→N Rentals; N→1 AspNetUsers |
| `Rentals` | StartDate, EndDate, TotalPrice, Status, Notes | VehicleId, CustomerId (FK, Restrict) |

Ek kısıtlar: `CK_Rentals_Dates` (EndDate > StartDate), `CK_Rentals_Total` (TotalPrice >= 0), `(VehicleId, StartDate, EndDate)` indeksi. `Customers.AppUserId` indekslidir; bir üyelik hesabının ilk kiralama talebinde otomatik bir `Customer` kaydı oluşturulur ve hesaba bağlanır.

## 5. Mimari

```
src/CarRentalPortal
├── Controllers/      Account, Dashboard, Vehicles, Brands, Categories, Customers, Rentals, Users,
│                     Reservations, Catalog, Database, Home
├── Hubs/             NotificationHub (SignalR, [Authorize(Roles = "Admin")])
├── Mapping/          MapProfile (AutoMapper)
├── Data/             AppDbContext (IdentityDbContext), DataSeeder, AppDbContextFactory
├── Models/           AppUser, Brand, Category, Vehicle, Customer, Rental (entity)
├── ViewModels/       Login/Register, Dashboard, VehicleForm/List, RentalForm/List, Brand/Category/Customer
│                     form, Availability, PublicViewModels (vitrin + rezervasyon)
├── Repositories/     GenericRepository<T> + VehicleRepository, RentalRepository, BrandRepository,
│                     CategoryRepository, CustomerRepository (hocanın düzeni: interface yok,
│                     SaveChangesAsync Add/Update/Delete içinde, Where() → IQueryable)
├── Services/         BookingService (tek kiralanabilirlik kuralı), DatabaseInfoService,
│                     NotificationFeed + NotificationPublisher (SignalR bildirimi)
├── Migrations/       InitialCreate, AddAspNetIdentity, CustomerAccountLink
├── Views/            Yönetim (SB Admin 2) + genel arayüz (_PublicLayout, Home, Catalog, Reservations)
└── wwwroot/          sb-admin-2 (Bootstrap 4.6 + Font Awesome 5), signalr, css/public.css, js/*
```

- **Repository Pattern:** `GenericRepository<T>` hocanın `CoreMVC-db-uygulama` projesindeki düzenle aynıdır (generic sınıf, arayüz yok, kaydetme repository içinde). Varlığa özel sorgular `VehicleRepository`, `RentalRepository`, `CustomerRepository` vb. içinde.
- **Model / ViewModel ayrımı:** entity sınıfları veritabanını, ViewModel'ler ekranı temsil eder; form doğrulamaları ViewModel'de (`DataAnnotations`).
- **AutoMapper:** `Mapping/MapProfile.cs` — `CreateMap<Entity, FormViewModel>().ReverseMap()` ve liste satırı eşlemeleri; kayıt `AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly())`.
- **Kimlik doğrulama ve yetki:** ASP.NET Core Identity; yönetim controller'ları `[Authorize(Roles = "Admin")]`, müşteri sayfaları `[Authorize]`, vitrin `[AllowAnonymous]`. Girişsiz istek 302 → `/Account/Login?ReturnUrl=…`; `User` rolü `/Vehicles`, `/Users`, `/Dashboard`'a giremez (→ `/Account/AccessDenied`).
- **CSRF:** tüm POST formlarında `[ValidateAntiForgeryToken]` + `@Html.AntiForgeryToken()`; AJAX POST'ta `RequestVerificationToken` başlığı.
- **Giriş güvenliği:** 10 başarısız denemeden sonra 5 dk hesap kilidi (Identity lockout); login/register POST'a IP başına 5/dk hız sınırı (HTTP 429). `returnUrl` yalnızca yerel adres (`Url.IsLocalUrl`) kabul edilir.
- **Oturum tazeliği:** rol veya hesap etkinliği değişince `SecurityStamp` güncellenir; `SecurityStampValidator` 1 dk aralıkla çalıştığı için değişiklik açık oturumlara en geç 1 dakikada yansır.
- **DB gezgini güvenliği:** `/Database` yalnız `sys.tables` allowlist'indeki tabloyu parametreli/kaçışlı sorguyla, salt okunur ve en fazla 25 satır gösterir; Identity'ye ait `PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`, `AuthenticatorKey` ve token değerleri maskelenir.
- **Kiralanabilirlik kuralı tek yerde:** `Services/BookingService.CheckAsync` — geçmiş tarih, tarih sırası, "Bakımda" aracı ve çakışma kontrollerini yapar. Admin AJAX'ı, admin POST'u, vitrin ve müşteri talebi aynı servisi çağırır.

### 5.1. Tasarım

- **Yönetim paneli:** SB Admin 2 v4.1.4 (Start Bootstrap, MIT; lisans `wwwroot/lib/sb-admin-2/LICENSE`). Şablonun Bootstrap 4.6.0 + jQuery + Font Awesome 5 paketleri kullanılır; kendi ek CSS'i `wwwroot/css/sb2-overrides.css` (9 satır).
- **Genel (müşteri) arayüz:** `_PublicLayout.cshtml` + `wwwroot/css/public.css` — koyu lacivert/mavi hero, 3 sütun araç kartları, iki sütun araç detayı + kiralama formu, mobil uyumlu. Aynı Bootstrap 4.6 / Font Awesome varlıkları kullanılır; ayrı şablon indirilmedi.
- **Araç görselleri:** Seed'de 7 araç için `wwwroot/img/cars/*.svg` stilize illüstrasyonlar atanır (`Vehicles.ImageUrl`). Görseli olmayan araçta kart otomatik araç ikonlu yer tutucu gösterir; yönetici panelinden URL ile gerçek fotoğraf girilebilir.

## 6. Genel arayüz ve kullanıcı sayfaları

| Sayfa | Yol | Ne yapar |
|---|---|---|
| Ana sayfa | `/` | Hero + tarih arama kartı, öne çıkan müsait araçlar, 3 adım anlatımı. Yönetici `/Dashboard`'a yönlenir. |
| Araç vitrini | `/Catalog` | Marka, kategori, metin ve tarih aralığı filtresi; seçilen tarihlerde müsait/dolu rozeti, müsaitler önce |
| Araç detayı | `/Catalog/Details/{id}` | Görsel, özellikler, günlük fiyat; tarih seçilince AJAX ile müsaitlik + toplam tutar; girişli kullanıcı için talep formu |
| Kiralama talebi | `/Reservations/Create` | Tarih, telefon, ehliyet no, not → `Reserved` durumunda kiralama kaydı; müşteri kaydı hesaba otomatik bağlanır |
| Rezervasyonlarım | `/Reservations` | Kullanıcının tüm kiralamaları, durum rozetleri; `Rezerve` olanları iptal edebilir |
| Kayıt / Giriş | `/Account/Register`, `/Account/Login` | Identity üyeliği; kayıt olan `User` rolü alır ve otomatik giriş yapar |
| Kullanıcı yönetimi | `/Users` (*Admin*) | Rol ver/al (Admin ↔ User), hesabı etkin/devre dışı bırak; ana `admin` hesabı korunur |
| Veritabanı | `/Database` (*Admin*) | Salt okunur tablo gezgini (SQL Server modunda) |

- Müşteri talebi gönderince yönetici panelinde **anlık SignalR bildirimi** oluşur; admin `/Rentals` listesinde `Rezerve` kaydı görüp düzenler/onaylar.
- Kullanıcı yalnızca kendi `Customer` kaydına bağlı rezervasyonları görür ve iptal edebilir; başkasının kaydını iptal etme denemesi `AccessDenied`'a yönlenir.

## 7. AJAX işlemleri (sayfa yenilenmeden)

| İşlem | Uç nokta | Ne yapar | JS |
|---|---|---|---|
| Araç durum değiştirme | `POST /Vehicles/ToggleStatus/{id}` | Müsait ↔ Bakımda; rozet + anahtar anında güncellenir | `admin.js` → `toggleVehicleStatus` |
| Admin müsaitlik + fiyat | `GET /Rentals/CheckAvailability?vehicleId&start&end[&rentalId]` | Kiralama formunda çakışma/tutar kontrolü | `admin.js` → `checkRentalAvailability` |
| Vitrin müsaitlik + fiyat | `GET /Catalog/CheckAvailability?id&start&end` | Detay/talep sayfasında müsaitlik kutusu, tutar, buton durumu | `public.js` |

Her üç uç da JSON döner; yetkisiz istekte login/AccessDenied'a yönlenir; yazma ucunda antiforgery zorunludur.

## 8. Rezervasyon çakışma kontrolü

`RentalRepository.IsVehicleAvailableAsync`:

```
iptal edilmemiş/tamamlanmamış etkin kayıtlar (Reserved, Active) arasında
   mevcut.StartDate < yeni.EndDate  &&  yeni.StartDate < mevcut.EndDate
ise araç doludur.
```

- `BookingService` formda (AJAX) ve POST sırasında aynı kuralı çalıştırır; istemci atlatılsa bile kayıt engellenir.
- Bakımdaki araç (`Status = Maintenance`) hiç rezerve edilemez.
- Kiralama süresi en fazla 365 gündür; toplam tutar her zaman sunucuda `gün × günlük fiyat` olarak yeniden hesaplanır, formdan tutar kabul edilmez.
- Müşteri ve araç kaydının varlığı POST'ta doğrulanır; müşteri formu ve plaka tekrarı (büyük/küçük harf duyarsız) doğrulama hatası döner.
- Aracın `Available/Rented` durumu, kiralama ekleme/düzenleme/iptal/silme işlemlerinde `RentalsController.SyncVehicleStatusAsync` yardımcısıyla etkin kiralamalara göre güncellenir; `Maintenance` durumundaki araca dokunulmaz.
- Veritabanında ayrıca `CK_Rentals_Dates` kısıtı vardır.

## 9. SignalR canlı bildirimler

- **Hub:** `/notificationHub` (`Hubs/NotificationHub.cs`, `[Authorize(Roles = "Admin")]`, `admins` grubu).
- **Kimlik doğrulama:** Hub, mevcut cookie oturumuna göre bağlanır. Admin olmayan kullanıcı ve anonim istek negotiate aşamasında reddedilir (302 → AccessDenied / Login).
- **Bellek içi feed:** `NotificationFeed` (singleton) son 25 bildirimi ve okunmamış sayısını tutar; yeni bağlanan yönetici `init` ile geçmişi + sayacı alır ("Tümünü okundu say" sıfırlar).
- **Olaylar:** yeni üye kaydı (`AccountController.Register`), yeni kiralama talebi (`ReservationsController.Create`), müşterinin kendi rezervasyonunu iptali (`ReservationsController.Cancel`), admin kiralama oluşturma/iptal (`RentalsController`), araç durumu değişimi (`VehiclesController.ToggleStatus`).
- "Tümünü okundu say" çağrısı yalnız tıklayan sekmeyi değil, `admins` grubundaki tüm açık yönetici sekmelerini sıfırlar; okunmamış sayacı yöneticiler arasında ortaktır (demo kapsamı).
- **İstemci:** `wwwroot/lib/signalr/signalr.min.js` (v8.0.7, yerel) + `wwwroot/js/notifications.js`; admin `_Layout` topbar'da çan + okunmamış rozeti + açılır bildirim listesi + sağ üstte toast. Sayfa yenilenmeden güncellenir.
- Bildirim listesi bellek içidir; uygulama yeniden başlayınca temizlenir (demo kapsamı).

## 10. Test kanıtları (bu makinede çalıştırıldı)

> Bu geliştirme makinesinde SQL Server yok; işlevsel testler **`UseInMemory=true`** (yalnız test) ile yapıldı. Gerçek SQL Server doğrulaması Windows'ta `docs/SQLSERVER-TEST-PLANI.md` ile yapılır — **henüz yapılmadı**.
>
> Repo ile gelen doğrulama betikleri: `scripts/verify-http.py` (stdlib HTTP duman testi; kullanıcı adı/şifre her çalışmada rastgele üretilir) ve `scripts/verify-sqlserver.ps1` (Windows'ta migration + şema + açılış kontrolü).

| Test | Sonuç |
|---|---|
| `dotnet build` / `dotnet build -c Release` | **0 hata, 0 uyarı** (AutoMapper 16.3.0) |
| Migration üretimi + idempotent SQL betiği (`db/01_create_database.sql`) | 3 migration + `Customers.AppUserId` FK/indeks DDL'i üretildi |
| Anonim `/`, `/Catalog`, `/Catalog/Details/4` | 200; vitrin ve detay herkese açık |
| Anonim `/Vehicles`, `/Reservations` | 302 → `/Account/Login?ReturnUrl=…` |
| Anonim AJAX `Catalog/CheckAvailability` | `available:true`, `totalPrice` dolu |
| Kayıt (user1) | 302 → `/`; `User` rolü; `/Vehicles` ve `/Users` → `/Account/AccessDenied` |
| Kayıt sonrası admin panelinde SignalR | Çan sayacı 1, toast, "Yeni üye" satırı |
| Kiralama talebi (user1, 3 gün) | 302 → `/Reservations`; "Rezerve", tutar ₺4.200,00; admin `/Rentals` listesinde görünür |
| SignalR yeni talep | Sayaç 2, toast, "Yeni kiralama talebi … (3 gün)" |
| Aynı araç + aynı tarih (user2) | "Seçilen araç bu tarih aralığında dolu." — kayıt açılmaz |
| Geçmiş tarih / geçersiz telefon | "Geçmiş tarih seçilemez." / telefon doğrulama hatası |
| Başkasının rezervasyonunu iptal | `AccessDenied` (cookie auth 302) |
| Kendi rezervasyonunu iptal | 302; durum "İptal"; admin bildirimi |
| Admin AJAX müsaitlik (dolu / boş / geçmiş) | Dolu → `available:false`; boş → `true` + tutar; geçmiş → mesaj |
| AJAX araç durumu (admin) | `{"ok":true,"status":2,"statusText":"Bakımda"}` |
| Bakımdaki araca POST ile kiralama | 200 + "Araç bakımda olduğu için kiralanamaz." (sunucu reddi) |
| SignalR negotiate | Admin 200; `User` ve anonim → reddedildi |
| `/Database` InMemory modu | 200 + açıklayıcı bilgi (500 yok) |
| `python3 scripts/verify-http.py` (InMemory sunucu) | **17/17 PASS** — anonim vitrin, kayıt, rol engeli, talep, çakışma reddi, kendi iptali, admin sayfaları |
| Playwright tarayıcı testi (Chromium) | SignalR canlı bildirim: admin çanı 10→11, toast \"Yeni kiralama talebi\"; vitrin→detay→talep→Rezervasyonlarım akışı; konsol hatası yok |
| Gerçek SQL Server (Windows) | ⏳ Henüz yapılmadı — `scripts/verify-sqlserver.ps1` + `docs/SQLSERVER-TEST-PLANI.md` |

## 11. Final gereksinim eşlemesi

| Final maddesi | Durum | Nerede |
|---|---|---|
| Kullanıcı arayüzü tasarımı (genel/müşteri tarafı) | ✅ | `_PublicLayout`, `Home`, `Catalog`, `wwwroot/css/public.css` |
| Kullanıcı sayfaları (araç listeleme/detay, kayıt, giriş, kiralama talebi, rezervasyonlarım) | ✅ | `CatalogController`, `ReservationsController`, `AccountController` + view'lar |
| ASP.NET Identity üyelik sistemi | ✅ | `AppUser`, `IdentityDbContext`, `Program.cs` |
| Rol yönetimi (Admin/User, `[Authorize(Roles)]`, rol atama ekranı) | ✅ | `UsersController` + `Views/Users/Index.cshtml` |
| Yönetici panelinde SignalR canlı bildirim/sayaç | ✅ | `Hubs/NotificationHub.cs`, `wwwroot/js/notifications.js` |
| GitHub kodlarının güncellenmesi | ✅ | `master` dalı (tek repo, ayrı repository yok) |
| 5 dakikayı geçmeyen tanıtım videosu | 🎬 Hazır (1:48, 1080p, sesli + altyazılı) | YouTube yüklemesi bekliyor — `arac-kiralama-tanitim-2dk.mp4` |

## 12. Sunum

- 5 dakikalık akış: `docs/DEMO-5DK.md`
- Seslendirme metni + çekim planı: `docs/VIDEO-SENARYOSU.md`
- Final raporu: `docs/FINAL-RAPORU.md`
- Soru-cevap: `docs/SUNUM-NOTLARI.md`
- Şartname eşlemesi: `docs/KONTROL-LISTESI.md`

## 13. Bilinen sınırlar (bilinçli)

- Görsel yükleme dosya olarak değil URL ile yapılır (seed'de yerel SVG'ler). Dosya yükleme eklenmedi.
- Demo kuralı: `Seed__AdminPassword` verilmezse `admin/admin` kullanılır ve seeder her açılışta şifreyi bu değere çeker; panelden değiştirilen admin şifresi ayar boşken bir sonraki açılışta geri alınır. Herkese açık yayında mutlaka `Seed__AdminPassword` ayarlanmalıdır.
- E-posta doğrulama / şifre sıfırlama akışı yoktur (ders kapsamı); e-posta benzersizliği zorunlu değildir.
- Eşzamanlı iki kiralama isteği aynı araç+tarih için aynı anda gelirse DB düzeyinde dışlayıcı kısıt/transaction yoktur; normal akışta `BookingService` kontrolü yeterlidir (ders kapsamı).
- `X-Forwarded-*` başlıkları tünel/proxy uyumu için tüm kaynaklardan kabul edilir; IP başına giriş hız sınırı sahte `X-Forwarded-For` ile atlatılabilir. Kurumsal dağıtımda `KnownProxies`/`KnownNetworks` daraltılmalıdır.
- SignalR bildirim listesi bellek içidir; restart'ta sıfırlanır. Ölçek için Redis backplane gerekir (bu projede yok).
- InMemory modu yalnız test/demo içindir; `UseInMemory` varsayılanı `false`'tur.

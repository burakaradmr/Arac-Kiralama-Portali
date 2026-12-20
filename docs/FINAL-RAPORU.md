# Araç Kiralama Portalı — Final Raporu

**Ders:** İnternet Programcılığı I · Dönem Final Projesi  
**Platform:** ASP.NET Core MVC (.NET 8)  
**Tarih:** Aralık 2026

---

## 1. Özet

Bu proje, ASP.NET Core MVC (.NET 8) altyapısıyla geliştirilmiş, hem yönetici hem de son kullanıcı (müşteri) arayüzüne sahip bir **araç kiralama portalıdır**. Proje; araç, marka, kategori ve müşteri yönetiminden oluşan bir CRUD yönetici paneli ile herkese açık bir araç vitrini, araç detay sayfası ve kimlik doğrulamalı kiralama talebi akışını bir araya getirir.

Projede EF Core Code First yaklaşımıyla oluşturulmuş 6 iş tablosu ve ASP.NET Core Identity altyapısından gelen standart üyelik tabloları kullanılmıştır. Veri erişimi, hocanın belirlediği düzene uygun şekilde generic repository sınıfları üzerinden yürütülür. Model/ViewModel ayrımı yapılmış, entity'ler arası dönüşüm AutoMapper ile sağlanmıştır.

Kullanıcı tarafında kayıt, giriş, araç vitrini, detay, tarih bazlı müsaitlik kontrolü (AJAX), kiralama talebi ve "Rezervasyonlarım" sayfaları bulunur. Yönetici tarafında SB Admin 2 tabanlı bir panel, SignalR canlı bildirim altyapısı ve salt okunur bir veritabanı gezgini yer alır.

Proje `dotnet build` ile sıfır hata ve sıfır uyarı vermektedir. `master` dalı tüm kaynak kodu, migration geçmişi ve belgeleriyle GitHub'da yayındadır.

---

## 2. Gereksinimler ve Şartname Eşlemesi (Final Maddeleri)

Final projesi şartnamesindeki her maddenin projedeki karşılığı aşağıdaki tabloda özetlenmiştir:

| # | Final gereksinimi | Nerede / Nasıl karşılandığı |
|---|---|---|
| 20 | Kullanıcı arayüzünün tasarımı (genel/müşteri tarafı) | `Views/Shared/_PublicLayout.cshtml`, `Views/Home/Index.cshtml`, `wwwroot/css/public.css` — koyu lacivert hero, responsive 3 sütun araç kartları, mobil uyumlu |
| 21 | Kullanıcı sayfaları (vitrin, detay, kayıt, giriş, kiralama talebi, rezervasyonlarım) | `CatalogController` + `ReservationsController` + `AccountController` + ilgili View'lar; her sayfa işlevseldir |
| 22 | ASP.NET Identity üyelik sistemi | `AppUser : IdentityUser<int>`, `AppDbContext : IdentityDbContext<AppUser, IdentityRole<int>, int>`, `Program.cs`'te `AddIdentity` yapılandırması |
| 23 | Rol (yetki) yönetimi — Admin/User, `[Authorize(Roles)]`, rol atama ekranı | `UsersController` → `ToggleRole` / `ToggleActive`; tüm yönetim controller'ları `[Authorize(Roles = "Admin")]` ile korunur |
| 24 | Yönetici panelinde SignalR canlı bildirim + sayaç | `Hubs/NotificationHub.cs`, `Services/NotificationFeed.cs`, `NotificationPublisher.cs`, `wwwroot/js/notifications.js` — çan simgesi, okunmamış rozeti, toast |
| 25 | GitHub kodlarının güncellenmesi | Tek repo `master` dalında tüm kaynak kodu, migration'lar ve dokümantasyon |
| 26 | 5 dakikayı geçmeyen tanıtım videosu | ⏳ Çekim planı `docs/DEMO-5DK.md` hazır; kayıt ve yükleme öğrenci sorumluluğunda |

> Ara sınavda istenen 19 maddenin tamamı (`docs/KONTROL-LISTESI.md` § Ara sınav maddeleri) önceki teslimde karşılanmıştı. Finalde bunlara ek olarak yukarıdaki 7 madde getirilmiştir.

---

## 3. Mimari ve Teknoloji Seçimleri

### 3.1. ASP.NET Core MVC (.NET 8)

Proje, .NET 8 uzun dönem destekli (LTS) sürüm üzerinde ASP.NET Core MVC şablonuyla oluşturulmuştur. Controller → ViewModel → View → Repository → EF Core katman akışı izlenir. Controller'lar iş mantığını repository ve servis sınıflarına devreder; kendi içlerinde yalnızca akış kontrolü ve model durumu (validation) yönetimi yapılır.

### 3.2. EF Core Code First + Migration

Veritabanı şeması C# entity sınıflarından (`Models/`) türetilir. İlişkiler, indeksler ve CHECK kısıtları `AppDbContext.OnModelCreating` içinde Fluent API ile tanımlanmıştır. Projede **3 migration** bulunur:

| Migration | İçerik |
|---|---|
| `InitialCreate` | `Brands`, `Categories`, `Vehicles`, `Customers`, `Rentals` tabloları, FK'lar, indeksler, CHECK kısıtları |
| `AddAspNetIdentity` | ASP.NET Core Identity tabloları (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetRoleClaims`, `AspNetUserTokens`) |
| `CustomerAccountLink` | `Customers.AppUserId` nullable FK → `AspNetUsers.Id`, indeks |

Açılışta `Program.cs`, SQL Server modunda `Database.MigrateAsync()` ile migration'ları otomatik uygular. InMemory demo modunda `EnsureCreatedAsync()` kullanılır (migration geçmişi olmadan şema oluşturma).

### 3.3. Repository Pattern (Hocanın Düzeni)

Hocanın `CoreMVC-db-uygulama` projesindeki düzen birebir uygulanmıştır:

- `GenericRepository<T>`: generic sınıf, **interface yok**, `AddAsync`/`UpdateAsync`/`DeleteAsync` her biri kendi içinde `SaveChangesAsync()` çağırır, `Where()` → `IQueryable<T>` döner.
- Her varlık için özel repository (`VehicleRepository`, `RentalRepository`, `BrandRepository`, `CategoryRepository`, `CustomerRepository`) `GenericRepository<T>`'den türer ve varlığa özel sorguları barındırır.
- `Program.cs`'te `AddScoped` ile DI container'a kaydedilir.

### 3.4. AutoMapper

`Mapping/MapProfile.cs`, `Profile` sınıfından türer. `CreateMap<Entity, FormViewModel>().ReverseMap()` ile form ↔ entity dönüşümleri, liste satırı eşlemelerinde ise `ForMember` ile navigation property'lerden string alanlara (`Brand.Name`, `Category.Name` vb.) projeksiyon yapılır. Kayıt `AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly())` şeklindedir — hocanın kullandığı imza ile aynı.

### 3.5. ASP.NET Core Identity

`AppUser : IdentityUser<int>` ile int tabanlı birincil anahtar kullanılır. `IdentityDbContext<AppUser, IdentityRole<int>, int>` üzerinden `AddEntityFrameworkStores<AppDbContext>()` yapılır. `AddIdentity` seçenekleri içinde:

- Şifre kuralları demo senaryosu için gevşetilmiştir (en az 5 karakter, rakam/özel karakter/büyük harf zorunlu değil).
- Hesap kilitleme: 10 başarısız denemede 5 dakika (`Lockout.MaxFailedAccessAttempts = 10`, `DefaultLockoutTimeSpan = 5 dk`).
- `SecurityStampValidatorOptions.ValidationInterval = 1 dk` ile rol veya hesap durumu değişikliği açık oturumlara en geç 1 dakikada yansır.
- Cookie: `HttpOnly = true`, `SameSite = Lax`, 2 saat ömür + sliding expiration.

### 3.6. SignalR

`Microsoft.AspNetCore.SignalR` paketi ile yönetici paneline canlı bildirim akışı sağlanır. Hub yalnızca `[Authorize(Roles = "Admin")]` ile korunur; `User` rolü veya anonim bağlantılar negotiate aşamasında reddedilir. İstemcide `signalr.min.js` (v8.0.7, yerel) kullanılır.

---

## 4. Veritabanı Tasarımı

### 4.1. Tablo Listesi

| Tablo | Açıklama | Başlıca alanlar |
|---|---|---|
| `AspNetUsers` | Identity kullanıcı hesabı | `Id` (int PK), `UserName`, `FullName`, `IsActive`, `CreatedAt` + Identity standart alanları |
| `AspNetRoles` | Identity rolleri | `Id` (int PK), `Name` |
| `AspNetUserRoles` | Kullanıcı-rol eşlemesi (çoka çok) | `UserId`, `RoleId` |
| `Brands` | Araç markaları | `Id` (PK), `Name` (unique), `Country` |
| `Categories` | Araç kategorileri | `Id` (PK), `Name` (unique), `Description` |
| `Vehicles` | Araçlar | `Id` (PK), `Plate` (unique), `Model`, `Year`, `DailyPrice`, `Status` (enum), `ImageUrl`, `BrandId` (FK), `CategoryId` (FK) |
| `Customers` | Müşteriler | `Id` (PK), `FullName`, `Email`, `Phone`, `LicenseNo`, `AppUserId` (nullable FK → `AspNetUsers.Id`) |
| `Rentals` | Kiralama kayıtları | `Id` (PK), `VehicleId` (FK), `CustomerId` (FK), `StartDate`, `EndDate`, `TotalPrice`, `Status` (enum), `Notes` |

### 4.2. İlişkiler ve Kısıtlar

```
Brands    1 ──── N Vehicles
Categories 1 ──── N Vehicles
Vehicles  1 ──── N Rentals
Customers 1 ──── N Rentals
AspNetUsers 1 ──── 0..1 Customers (AppUserId)
```

Tüm yabancı anahtarlar `DeleteBehavior.Restrict` ile korunur; bir marka silinmeden önce araçların, bir araç silinmeden önce kiralama kayıtlarının silinmesi gerekir. Veritabanı düzeyinde:

- `CK_Rentals_Dates`: `EndDate > StartDate` zorunlu.
- `CK_Rentals_Total`: `TotalPrice >= 0` zorunlu.
- `(VehicleId, StartDate, EndDate)` üzerinde bileşik indeks (çakışma sorgusu performansı için).
- `Customers.AppUserId` indekslidir.
- `Brands.Name`, `Categories.Name`, `Vehicles.Plate` unique indekslidir.

### 4.3. Örnek Veri (Seed)

`DataSeeder`, açılışta veritabanı boşsa şu verileri yükler:

- 5 marka (Renault, Fiat, Volkswagen, Toyota, Hyundai)
- 4 kategori (Ekonomik, SUV, Lüks, Ticari)
- 7 araç (günlük ₺800–₺1.800 arası, SVG illüstrasyonlu)
- 4 müşteri (uygulama üyeliği olmayan demo kayıtlar)
- 4 kiralama (2 tamamlanmış, 1 aktif, 1 rezerve)

Admin hesabı (`admin` kullanıcı adı) her zaman `Admin` rolünde tutulur. Şifre `Seed:AdminPassword` yapılandırma değerinden okunur; ayar boşsa demo kolaylığı için `admin` kullanılır.

---

## 5. Güvenlik

### 5.1. ASP.NET Core Identity

Şifreler `PasswordHasher` ile PBKDF2-HMAC-SHA512 algoritması kullanılarak hash'lenir (100.000 iterasyon + rastgele tuz). Veritabanında hiçbir düz metin şifre bulunmaz.

### 5.2. Rol Tabanlı Yetkilendirme

- `Admin` rolü: tüm yönetim controller'ları (`VehiclesController`, `RentalsController`, `UsersController`, `BrandsController`, `CategoriesController`, `CustomersController`, `DashboardController`, `DatabaseController`) ve `NotificationHub`.
- `User` rolü: `ReservationsController` (kendi rezervasyonları), `AccountController.Logout`.
- Anonim: `HomeController.Index`, `CatalogController`, `AccountController.Login/Register/AccessDenied`.

Yetkisiz istekler cookie Authentication ile 302 yönlendirmesine tabi tutulur: `User` rolü yönetim sayfasına giderse `/Account/AccessDenied`, anonim ise `/Account/Login?ReturnUrl=…`.

### 5.3. CSRF Koruması

Tüm POST formlarında `[ValidateAntiForgeryToken]` attribute'ü ve `@Html.AntiForgeryToken()` kullanılır. AJAX POST isteklerinde (`VehiclesController.ToggleStatus`) `RequestVerificationToken` başlığı zorunludur.

### 5.4. XSS Koruması

Razor view engine varsayılan olarak tüm `@Model.Property` çıktılarını HTML-encode eder. Kullanıcı girdileri sunucu tarafında `Trim()` ile temizlenir. `returnUrl` parametresi `Url.IsLocalUrl()` ile doğrulanır; açık yönlendirme (open redirect) engellenir.

### 5.5. Hız Sınırı (Rate Limiting)

`Program.cs`'te `AddRateLimiter` ile `login` adlı bir fixed-window policy tanımlanmıştır: IP başına dakikada 5 deneme. `AccountController.Login` ve `Register` POST action'ları `[EnableRateLimiting("login")]` ile işaretlenmiştir. Aşımda HTTP 429 döner.

### 5.6. Hesap Kilitleme (Lockout)

`PasswordSignInAsync(lockoutOnFailure: true)` ile 10 başarısız deneme sonrası hesap 5 dakika kilitlenir. Kilitlenen hesaba özel hata mesajı gösterilir.

### 5.7. SecurityStamp Doğrulaması

Rol değişikliği (`ToggleRole`) ve hesap durumu değişikliği (`ToggleActive`) sonrası `UpdateSecurityStampAsync()` çağrılır. `SecurityStampValidator` 1 dakika aralıkla cookie'yi yeniden doğrular. Devre dışı bırakılan veya rolü kaldırılan kullanıcının açık oturumu en geç 1 dakika içinde geçersiz olur.

### 5.8. Veritabanı Gezgini Güvenliği

`/Database` yalnız `Admin` rolüne açıktır. `DatabaseInfoService`, tablo adını `sys.tables` allowlist'inden parametreli sorguyla doğrular; bulunamayan tablo adı `null` döndürür. En fazla 50 satır (`TOP 50`) salt okunur olarak gösterilir. Identity'ye ait `PasswordHash`, `SecurityStamp`, `ConcurrencyStamp`, `AuthenticatorKey` ve token `Value` sütunları `•••` ile maskelenir. Hücre değerleri 160 karakterde kesilir.

---

## 6. Genel Arayüz Akışı ve AJAX

### 6.1. Genel (Müşteri) Arayüzü

Genel arayüz `_PublicLayout.cshtml` (üst menü: Ana Sayfa, Araçlar, Giriş/Kayıt veya kullanıcı menüsü) ve `wwwroot/css/public.css` ile şekillendirilmiştir:

| Sayfa | Yol | Akış |
|---|---|---|
| **Ana sayfa** | `/` | Hero banner + tarih alanlı arama kartı; "Öne Çıkan Araçlar" bölümünde en yeni 6 müsait araç; 3 adım açıklaması (Araç Seç → Tarih Belirle → Talebi Gönder). Yönetici `/Dashboard`'a yönlenir. |
| **Araç vitrini** | `/Catalog` | Marka, kategori, metin araması ve tarih aralığı filtreleri. Tarih seçildiyse her araç kartında müsait/dolu rozeti; müsaitler önce sıralanır. |
| **Araç detayı** | `/Catalog/Details/{id}` | Sol sütun: büyük araç görseli, marka, model, yıl, plaka, kategori. Sağ sütun: günlük fiyat, tarih seçici, AJAX müsaitlik kutusu, toplam tutar. Girişli kullanıcıya "Kiralamak İstiyorum" butonu. |
| **Kiralama talebi** | `/Reservations/Create?vehicleId=&start=&end=` | Önceki sayfadan gelen araç + tarihlerle açılır. Telefon, ehliyet no, not alanları. Sunucu tarafı `BookingService` doğrulaması. Kayıt `Reserved` durumunda oluşturulur. |
| **Rezervasyonlarım** | `/Reservations` | Kullanıcının kendi `Customer` kaydına bağlı tüm kiralamaları; durum rozeti; `Reserved` olanlar iptal edilebilir. Başkasının rezervasyonunu iptal denemesi `Forbid()` döner. |
| **Kayıt / Giriş** | `/Account/Register`, `/Account/Login` | Identity üyeliği; kayıt olan `User` rolü alır, otomatik giriş yapar, yöneticiye SignalR bildirimi gider. |

### 6.2. AJAX İşlemleri

| İşlem | HTTP | Uç nokta | JSON yanıtı | Tetikleyen JS |
|---|---|---|---|---|
| Araç durum anahtarı | POST | `/Vehicles/ToggleStatus/{id}` | `{ok, status, statusText}` | `admin.js` |
| Admin müsaitlik + tutar | GET | `/Rentals/CheckAvailability?vehicleId&start&end[&rentalId]` | `{available, days, totalPrice, message}` | `admin.js` |
| Vitrin müsaitlik + tutar | GET | `/Catalog/CheckAvailability?id&start&end` | `{available, days, totalPrice, message}` | `public.js` |

Üç uç nokta da `BookingService.CheckAsync()` metodunu çağırır — kuralın tek kaynağı.

### 6.3. Müsaitlik Kontrolü

`BookingService.CheckAsync()` sırasıyla şunları kontrol eder:

1. Araç mevcut mu?
2. `EndDate > StartDate` mi?
3. Başlangıç tarihi bugünden önce mi?
4. Kiralama süresi ≤ 365 gün mü?
5. Araç `Maintenance` durumunda mı?
6. `RentalRepository.IsVehicleAvailableAsync()` ile çakışma var mı?

Çakışma algoritması: `(iptal edilmemiş/tamamlanmamış kiralamalar) ∧ (mevcut.StartDate < yeni.EndDate) ∧ (yeni.StartDate < mevcut.EndDate)` → araç dolu.

---

## 7. SignalR Canlı Bildirim

### 7.1. Sunucu Tarafı

`NotificationHub`, `[Authorize(Roles = "Admin")]` ile korunur. Bağlanan yönetici `admins` grubuna eklenir ve `init` mesajıyla mevcut bildirim listesini + okunmamış sayısını alır.

`NotificationFeed` (singleton) son 25 bildirimi ve okunmamış sayacını bellek içinde tutar. `NotificationPublisher` (scoped), controller'lardan çağrılır; feed'e ekleme yapar ve `admins` grubuna `notification` mesajı gönderir.

**Bildirim tetikleyicileri ve olaylar:**

| Olay | Controller / Action | Bildirim türü |
|---|---|---|
| Yeni üye kaydı | `AccountController.Register` | `user` |
| Yeni kiralama talebi | `ReservationsController.Create` | `request` |
| Müşteri rezervasyon iptali | `ReservationsController.Cancel` | `warning` |
| Admin kiralama oluşturma | `RentalsController.Create` | `request` |
| Admin kiralama iptali | `RentalsController.Cancel` | `warning` |
| Araç durumu değişimi | `VehiclesController.ToggleStatus` | `vehicle` |

### 7.2. İstemci Tarafı

`wwwroot/js/notifications.js`, SignalR bağlantısını kurar ve şu olayları dinler:

- `init`: mevcut bildirim listesini ve okunmamış sayacını dropdown'a doldurur.
- `notification`: yeni bildirimi listenin başına ekler, sayacı artırır, sağ üstte toast gösterir.
- `read`: "Tümünü okundu say" butonu tıklandığında sayaç sıfırlanır; `markallread` hub metodu çağrılır ve `admins` grubundaki tüm sekmeler sıfırlanır.

Topbar'daki çan simgesi ve okunmamış rozeti, sayfa yenilenmeden gerçek zamanlı güncellenir.

---

## 8. Test ve Doğrulama

### 8.1. Derleme

`dotnet build` ve `dotnet build -c Release` komutları **0 hata, 0 uyarı** ile tamamlanmaktadır.

### 8.2. InMemory Demo Testleri

Geliştirme makinesinde SQL Server bulunmadığı için işlevsel testler `UseInMemory=true` ortam değişkeni ile yapılmıştır. InMemory modunda:

- Migration çalıştırılmaz; `EnsureCreatedAsync()` ile şema oluşturulur.
- Tüm CRUD işlemleri, kimlik doğrulama, rol yönetimi, AJAX uç noktaları ve SignalR bağlantıları test edilmiştir.
- `scripts/verify-http.py` (stdlib HTTP duman testi) ile 17/17 kontrol PASS; Playwright (Chromium) ile admin SignalR canlı bildirimi ve vitrin→detay→talep→Rezervasyonlarım akışı doğrulanmış, tarayıcı konsolunda hata alınmamıştır.

Test edilen başlıca senaryolar:

- Anonim erişim: `/`, `/Catalog`, `/Catalog/Details/{id}` → 200
- Yetkisiz erişim: `/Vehicles`, `/Reservations` → 302 → `/Account/Login`
- Kayıt → `User` rolü → yönetim sayfalarına erişim reddi (`/Account/AccessDenied`)
- Kayıt sonrası SignalR bildirimi (yönetici panelinde)
- Kiralama talebi → `Reserved` durumu → admin listesinde görünürlük
- Aynı araç + aynı tarih → "dolu" reddi
- Geçmiş tarih / geçersiz telefon → doğrulama hatası
- Başkasının rezervasyonunu iptal → `Forbid()` / AccessDenied
- Kendi rezervasyonunu iptal → durum `Cancelled` + admin bildirimi
- AJAX müsaitlik (dolu/boş/geçmiş) → doğru JSON yanıtları
- AJAX araç durumu değiştirme → `{ok:true, status:2, statusText:"Bakımda"}`
- Bakımdaki araca POST ile kiralama → sunucu reddi
- SignalR negotiate: Admin 200, User/anonymous red
- `/Database` InMemory → açıklayıcı bilgi sayfası

### 8.3. Windows / SQL Server Test Planı

Gerçek SQL Server üzerinde doğrulama için `docs/SQLSERVER-TEST-PLANI.md` hazırlanmıştır. Bu planda migration uygulama, `db/01_create_database.sql` ile şema doğrulama ve LocalDB üzerinde uygulamanın başlatılması adımları yer alır. Bu testler geliştirme makinesinde SQL Server olmadığı için henüz uygulanmamıştır.

---

## 9. Bilinen Sınırlar

Aşağıdaki sınırlamalar bilinçli tercihlerdir; ders kapsamı veya demo senaryosu gereğidir:

1. **Görsel yükleme:** Araç görselleri dosya yükleme ile değil, URL (`ImageUrl`) ile yönetilir. Seed verisinde 7 araç için yerel SVG illüstrasyonlar (`wwwroot/img/cars/*.svg`) atanmıştır. Yönetici panelinden harici URL girilebilir.

2. **Demo admin şifresi:** `Seed__AdminPassword` ortam değişkeni ayarlanmazsa şifre `admin` olarak kalır ve her açılışta seeder bu değere sıfırlar. Panelden değiştirilse bile bir sonraki açılışta geri alınır. Gerçek yayında mutlaka `Seed__AdminPassword` ayarlanmalıdır.

3. **E-posta doğrulama / şifre sıfırlama:** Yoktur. `EmailConfirmed = true` varsayılandır. Ders kapsamı dışındadır.

4. **Eşzamanlı kiralama çakışması:** Aynı araç + aynı tarih için eşzamanlı iki istek gelirse, veritabanı düzeyinde dışlayıcı kısıt veya transaction yoktur. Normal akışta `BookingService` kontrolü yeterlidir.

5. **SignalR kalıcılığı:** Bildirim listesi (`NotificationFeed`) bellek içi singleton'dır; uygulama yeniden başladığında temizlenir. Ölçeklendirme için Redis backplane gerekir (bu projede yok).

6. **IP hız sınırı:** `X-Forwarded-For` başlığı tüm kaynaklardan kabul edilir; sahte başlıkla hız sınırı atlatılabilir. Kurumsal dağıtımda `KnownProxies`/`KnownNetworks` daraltılmalıdır.

7. **InMemory modu:** Yalnızca test ve demo içindir. `UseInMemory` varsayılan değeri `false`'tur; üretimde SQL Server kullanılmalıdır.

---

## 10. Sonuç ve Geliştirme Fikirleri

### 10.1. Sonuç

Proje, İnternet Programcılığı I dersinin final şartnamesindeki tüm teknik gereksinimleri karşılamaktadır: ASP.NET Core MVC (.NET 8), EF Core Code First + Migration, Repository Pattern (hocanın düzeni), Model/ViewModel ayrımı, AutoMapper, ASP.NET Core Identity + rol yönetimi, genel kullanıcı arayüzü, müşteri sayfaları, SignalR canlı bildirimler, AJAX etkileşimleri ve güvenlik önlemleri. Proje derleme hatası vermemekte ve InMemory modda uçtan uca test edilmiş durumdadır.

### 10.2. Geliştirme Fikirleri

Projenin ileriye dönük geliştirilmesi için öneriler:

- **Gerçek dosya yükleme:** Araç görselleri için çoklu resim yükleme ve sunucu tarafı yeniden boyutlandırma.
- **E-posta entegrasyonu:** Kayıt onayı, şifre sıfırlama ve kiralama durumu değişikliklerinde otomatik e-posta bildirimi.
- **Ödeme simülasyonu:** Kiralama talebi sırasında sahte ödeme adımı ve "ödeme alındı" durum takibi.
- **Rezervasyon takvimi:** FullCalendar veya benzeri bir kütüphane ile araç bazlı görsel müsaitlik takvimi.
- **Raporlama:** Gelir grafiği, en çok kiralanan araçlar, aylık doluluk oranı gibi Chart.js tabanlı Dashboard widget'ları.
- **Redis backplane:** SignalR'ın birden çok sunucuda çalışabilmesi için Redis scale-out.
- **API katmanı:** Mobil uygulama veya üçüncü taraf entegrasyonu için REST API.
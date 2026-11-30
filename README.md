# Araç Kiralama Portalı — Yönetici Paneli

**Ders:** İnternet Programcılığı I · **Öğrenci no:** 20251129012 · **Ara sınav:** 30 Kasım 2026, 10.30

**GitHub:** https://github.com/burakaradmr/Arac-Kiralama-Portali

> **Bu dal: `net7-uyumlu`** — hedef çatı `net7.0`, EF Core 7.0.20. `master` dalı .NET 8 olarak kalır ve canlı site onu kullanır. Bu dalda tasarım, işlev ve veritabanı şeması aynıdır; yalnızca çatı ve paket sürümleri düşürülmüştür.

ASP.NET Core MVC (**net7.0** dalı) + SQL Server + EF Core (Code First & Migration) + Repository Pattern + Cookie Authentication + Bootstrap 5 yönetici paneli. Responsive, AJAX destekli, GitHub'a yüklenebilir.

---

## 1. Gereksinimler

| Bileşen | Sürüm |
|---|---|
| Visual Studio 2022 | 17.4+ (.NET 7 desteği) |
| .NET SDK | **7.0** (8.0 SDK ile de derlenir) |
| SQL Server | LocalDB (VS ile gelir) veya SQL Server 2019/2022 / Express |
| EF Core 7 araçları | `dotnet tool install --global dotnet-ef --version 7.0.20` |

## 2. Hızlı başlangıç (Visual Studio 2022)

1. `CarRentalPortal.sln` dosyasını aç.
2. `src/CarRentalPortal/appsettings.json` içindeki bağlantı dizesi varsayılan olarak **LocalDB**'dir:
   ```
   Server=(localdb)\MSSQLLocalDB;Database=CarRentalPortalDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
   ```
3. **F5**. Uygulama açılışta `Database.Migrate()` çağırır, veritabanını ve tabloları kendisi oluşturur, örnek verileri ekler.
4. Tarayıcıda `/Account/Login` açılır.

### Yerel çalıştırmada tarayıcı uyarıları
- `http://localhost:5256` adresinde Chrome "Not secure" yazar; bu **hata değil**, sayfa HTTP ile açıldığı için verilen etikettir. Giriş ve tüm işlevler çalışır.
- Uyarıyı kaldırmak istersen HTTPS profili kullan:
  ```powershell
  dotnet dev-certs https --trust
  dotnet run --project src/CarRentalPortal --launch-profile https
  ```
- Daha önce farklı bir sürüm/port ile giriş yaptıysan eski oturum çerezi kalır; "400" veya yönlendirme döngüsü görürsen çerezleri temizle (veya gizli sekme).

### Giriş bilgileri
- Kullanıcı adı: **admin**
- Şifre **kodda sabit değildir**. Öncelik sırası:
  1. `CRP_ADMIN_PASSWORD` ortam değişkeni (önerilen)
  2. `Seed:AdminPassword` yapılandırma değeri
  3. Hiçbiri yoksa **varsayılan demo şifresi** kullanılır: kullanıcı `admin`, şifre `admin` (konsola uyarı düşer).
     ```
     warn: Program[0]
            Varsayilan demo sifresi kullaniliyor: admin / admin
     ```
     Yerelde denemek için yeterli; gerçek kullanımda ortam değişkeni tanımlayın.
  ```powershell
  $env:CRP_ADMIN_PASSWORD="KendiGucluSifreniz!"   # en az 10 karakter
  dotnet run
  ```
- Şifreler **hash'lenerek** (ASP.NET Core `PasswordHasher`, PBKDF2-HMAC-SHA512, 100k iterasyon + rastgele tuz) saklanır; düz metin yoktur. Sabit/demo şifre yoktur.

## 3. Komut satırı ile çalıştırma

```bash
dotnet restore
dotnet build                        # 0 hata / 0 uyarı
dotnet ef database update           # (opsiyonel) migration'ı elle uygula
dotnet run --project src/CarRentalPortal
```

SQL Server Express / tam sürüm kullanacaksanız bağlantı dizesini değiştirin:

```json
"DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=CarRentalPortalDb;Trusted_Connection=True;TrustServerCertificate=True"
```

LocalDB yoksa Docker ile:
```bash
docker compose -f docker-compose.sqlserver.yml up -d
# appsettings.json: Server=localhost,1433;Database=CarRentalPortalDb;User Id=sa;Password=<sifre>;TrustServerCertificate=True
```

## 3.1. Veritabanını görme (LocalDB)

- **SSMS:** Server `(localdb)\MSSQLLocalDB` · Windows Authentication → Databases → CarRentalPortalDb → Tables → sağ tık → *Select Top 1000 Rows*
- **Visual Studio:** View → SQL Server Object Explorer → aynı yol → *View Data*
- **Terminal:** `sqlcmd -S "(localdb)\MSSQLLocalDB" -d CarRentalPortalDb -Q "SELECT * FROM Vehicles"`
- **Uygulama içi:** `/Database` (admin girişi) — salt okunur tablo gezgini

## 4. Veritabanı ilk kurulumu

- **Otomatik:** uygulama açılışta `Migrate()` + seed çalıştırır.
- **Elle (SSMS):** `db/01_create_database.sql` betiği idempotenttir; `sqlcmd -S . -i db/01_create_database.sql` ile de uygulanabilir.
- **Migration eklemek:** `dotnet ef migrations add <Ad> -p src/CarRentalPortal` → `dotnet ef database update`.

### Tablolar ve ilişkiler
| Tablo | Alanlar (özet) | İlişki |
|---|---|---|
| `Users` | Username (unique), PasswordHash, Role, IsActive | — |
| `Brands` | Name (unique), Country | 1→N Vehicles |
| `Categories` | Name (unique), Description | 1→N Vehicles |
| `Vehicles` | Plate (unique), Model, Year, DailyPrice, Status, ImageUrl | BrandId, CategoryId (FK, Restrict) |
| `Customers` | FullName, Email, Phone, LicenseNo | 1→N Rentals |
| `Rentals` | StartDate, EndDate, TotalPrice, Status | VehicleId, CustomerId (FK, Restrict) |

Ek kısıtlar: `CK_Rentals_Dates` (EndDate > StartDate), `CK_Rentals_Total` (TotalPrice >= 0), `(VehicleId, StartDate, EndDate)` indeksi.

## 5. Mimari

```
src/CarRentalPortal
├── Controllers/      Account, Dashboard, Vehicles, Brands, Categories, Customers, Rentals, Home
├── Data/             AppDbContext, DataSeeder
├── Models/           User, Brand, Category, Vehicle, Customer, Rental (entity)
├── ViewModels/       Login, Dashboard, VehicleForm/List, RentalForm/List, Brand/Category/Customer form, Availability
├── Repositories/     IRepository<T> + Repository<T>, IVehicleRepository, IRentalRepository, …
├── Services/         PasswordService (hash/verify)
├── Migrations/       InitialCreate
├── Views/            Bootstrap 5 yönetim şablonu (sidebar + kartlar + tablolar)
└── wwwroot/          bootstrap, bootstrap-icons, admin.css, admin.js
```

- **Repository Pattern:** generic `IRepository<T>` + varlığa özel arayüzler; controller'lar DbContext'e doğrudan dokunmaz.
- **Model / ViewModel ayrımı:** entity sınıfları veritabanını, ViewModel'ler ekranı temsil eder; form doğrulamaları ViewModel'de (`DataAnnotations`).
- **Kimlik doğrulama:** Cookie Authentication; `[Authorize]` tüm yönetim controller'larında. Giriş yapılmadan `/`, `/Vehicles`, `/Rentals` … istekleri `/Account/Login?ReturnUrl=…` adresine yönlenir.
- **CSRF:** tüm POST formlarında `[ValidateAntiForgeryToken]` + `@Html.AntiForgeryToken()`.

## 5.1. Tasarım: SB Admin 2 (Start Bootstrap)

Arayüz, **SB Admin 2 v4.1.4** şablonundan uyarlanmıştır (orijinal kaynak: https://github.com/StartBootstrap/startbootstrap-sb-admin-2 · https://startbootstrap.com/theme/sb-admin-2).

- **Lisans:** MIT — Copyright (c) 2013-2021 Start Bootstrap LLC. Lisans metni `src/CarRentalPortal/wwwroot/lib/sb-admin-2/LICENSE` altında korunur.
- **Şablondan alınanlar:** `css/sb-admin-2.min.css`, `js/sb-admin-2.min.js`, `vendor/bootstrap` (Bootstrap **4.6.0**), `vendor/jquery-easing`, `vendor/fontawesome-free` (Font Awesome 5).
- **Kendi yazdığımız:** yalnızca Razor view'lar (sidebar/topbar/kart/tablo/form işaretlemesi) ve **9 satırlık** `wwwroot/css/sb2-overrides.css` (araç görseli boyutu, ince progress çubuğu, marka adı tek satır).
- **Sürüm uyumu:** Şablonun kendi Bootstrap 4.6.0 JS paketi + projedeki jQuery 3.6.0 kullanılır; önceki Bootstrap 5 dosyaları ve bootstrap-icons kaldırıldı, böylece iki farklı Bootstrap sürümü aynı sayfada yüklenmiyor. jQuery-validation (unobtrusive) doğrulaması aynı jQuery ile çalışır.
- **Özelleştirme sınırı:** Dashboard, araçlar, markalar, kategoriler, müşteriler, kiralamalar ve giriş ekranı şablonun kart/tablo/form bileşenleriyle yeniden yazıldı; controller, repository, EF Core, SQL Server ve AJAX uçlarında **tek satır değişiklik yapılmadı**.
- Şablonun Google Fonts (Nunito) bağlantısı bilinçli olarak eklenmedi; harici istek olmadan sistem fontuyla çalışır.

## 6. AJAX işlemleri (sayfa yenilenmeden)

| İşlem | Uç nokta | Ne yapar |
|---|---|---|
| Araç durum değiştirme | `POST /Vehicles/ToggleStatus/{id}` | Müsait ↔ Bakımda; satırdaki rozet ve anahtar anında güncellenir (`wwwroot/js/admin.js` → `toggleVehicleStatus`) |
| Müsaitlik + fiyat sorgusu | `GET /Rentals/CheckAvailability?vehicleId&start&end` | Kiralama formunda tarih seçilince çalışır; çakışma varsa uyarı verir, yoksa gün sayısı ve toplam tutarı doldurur |

Her iki uç da JSON döner ve yetkisiz istekte 302 → login'e yönlendirir; POST'ta antiforgery başlığı zorunludur.

## 7. Rezervasyon çakışma kontrolü

`RentalRepository.IsVehicleAvailableAsync` şu kuralı uygular:

```
iptal/tamamlanmamış kayıtlar arasında
   mevcut.StartDate < yeni.EndDate  &&  yeni.StartDate < mevcut.EndDate
ise araç doludur.
```

- AJAX kontrolü (form) + sunucu tarafı doğrulama (POST sırasında) **birlikte** çalışır; istemci atlatılsa bile kayıt engellenir.
- Bakımdaki araç (`Status = Maintenance`) **kiralanamaz**: AJAX kontrolü ve sunucu tarafı doğrulama aynı `VehicleUsableAsync` kuralını kullanır (hem oluşturma hem düzenleme). Denenirse "Araç bakımda olduğu için kiralanamaz." döner, kayıt oluşmaz.
- Veritabanında ayrıca `CK_Rentals_Dates` kısıtı vardır.

## 7.1. Gerçek SQL Server doğrulaması (Windows)

Geliştirme bu makinede SQL Server olmadığı için işlevsel testler `UseInMemory` (yalnız test) ile yapıldı; **SQL Server'a karşı test Windows makinesinde yapılmalıdır.** Hazır betik ve plan:

```powershell
.\scripts\verify-sqlserver.ps1                 # derleme + migration + şema + HTTP kontrolü
# Ayrıntılı adımlar ve CRUD/AJAX matrisi:
#   docs/SQLSERVER-TEST-PLANI.md
```

## 8. Test kanıtları (bu makinede çalıştırıldı)

| Test | Sonuç |
|---|---|
| `dotnet build` | **0 hata, 0 uyarı** |
| Migration üretimi + SQL betiği (`db/01_create_database.sql`) | Başarılı (SQL Server DDL üretildi) |
| Girişsiz `GET /` ve `/Vehicles` | **302 → /Account/Login** |
| Yanlış şifre | Form yeniden gelir, "Kullanıcı adı veya şifre hatalı." |
| Doğru giriş | 302 → panel, çerez oluşur |
| Araç ekleme / listeleme / filtre | 302 → listede görünür |
| Müşteri ekleme | Kayıt oluşur, listede görünür |
| Kiralama oluşturma (boş araç) | 302 → listede, tutar = gün × günlük fiyat |
| **Çakışan kiralama** | "Seçilen araç bu tarih aralığında dolu." — kayıt açılmaz |
| Geçmiş tarih | "Geçmiş tarih seçilemez." |
| **AJAX durum değiştirme** | `{"ok":true,"status":2,"statusText":"Bakımda"}` |
| **AJAX müsaitlik** | Dolu araç → `available:false`; boş araç → `available:true` + tutar |
| CSRF token'sız POST | **400** |
| Çıkış sonrası korumalı sayfa | 302 → login |
| Rastgele admin şifresi (env yok) | Üretildi (16 karakter), konsola bir kez yazıldı, giriş başarılı |
| Eski sabit demo şifresi | Artık yok — kodda sabit şifre bulunmuyor |

> **Kapsam notu:** Bu makinede SQL Server/Docker yetkisi yok; bu nedenle gerçek SQL Server'a karşı migration/CRUD testi **yapılmadı**. SQL Server tarafı `db/01_create_database.sql` (EF'in ürettiği DDL) ve `docs/SQLSERVER-TEST-PLANI.md` ile hazırlandı. Sınav makinesinde `UseInMemory=false` (varsayılan) + LocalDB/SQL Server ile `scripts/verify-sqlserver.ps1` çalıştırıldığında tam doğrulama tamamlanır.

## 9. Sunum akışı (5 dakika)

1. `/Account/Login` → girişsiz `/Vehicles`'a gitmeyi dene → login'e atıldığını göster.
2. admin ile giriş → Panel: araç/kiralama/ciro kartları, son kiralamalar, marka dağılımı.
3. **Araçlar** → yeni araç ekle → listede filtrele → satırdaki **AJAX anahtarı** ile Müsait/Bakımda değiştir (sayfa yenilenmiyor).
4. **Kiralamalar → Yeni kiralama** → araç + tarihleri seç → AJAX müsaitlik kutusu yeşil ve tutar otomatik; dolu bir araca aynı tarihleri ver → kırmızı uyarı.
5. Aynı kaydı POST ile zorla → sunucu reddeder (çakışma kontrolü).
6. **Markalar/Kategoriler/Müşteriler** CRUD → silme engelleri (ilişkili kayıt varsa).
7. Çıkış → korumalı sayfaya erişim engeli.

## 10. GitHub'a yükleme

- `.gitignore` hazır (`bin/`, `obj/`, `.vs/`, `appsettings.*.local.json`, `.env`).
- **Sır yok:** bağlantı dizesi LocalDB/Trusted_Connection (parolasız); yönetici şifresi kod içinde tutulmaz, ortam değişkeni/seed ayarı ile verilir.
- Yüklemeden önce kontrol:
  ```bash
  grep -rniE "password=|pwd=|apikey|secret" --include=*.cs --include=*.json . | grep -v "PasswordHash" | grep -v "AdminPassword"
  ```
- Önerilen: public repo + `db/01_create_database.sql` + bu README.

## 11. Bilinen sınırlar (bilinçli)

- Bu aşamada **ASP.NET Identity, SignalR ve kapsamlı müşteri arayüzü** kapsam dışı (final gereksinimleri).
- Görsel yükleme URL ile yapılır (dosya yükleme finalde).
- Loglama/audit, sayfalama ve rol yönetimi ekranı finalde eklenebilir.

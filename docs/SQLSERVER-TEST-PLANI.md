# Windows / Gerçek SQL Server Doğrulama Planı

> Bu geliştirme makinesinde SQL Server yoktu; işlevsel testler `UseInMemory=true` ile yapıldı
> (`scripts/verify-http.py`: 17/17 PASS + Playwright SignalR testi). Bu belge, projeyi
> **Windows'ta gerçek SQL Server / LocalDB** ile açmadan önce ve sonra yapılacak kontrolleri listeler.
> Her maddeyi çalıştırdıkça `[ ]` → `[x]` yapın; sonuna tarih/sonuç yazın.

## 0. Ön koşullar

- [ ] Windows 10/11 + Visual Studio 2022 (17.8+, **ASP.NET ve web geliştirme** + *.NET 8* iş yükleri)
- [ ] `.NET 8 SDK` (`dotnet --version` → 8.0.x)
- [ ] SQL Server LocalDB (VS ile gelir) **veya** SQL Server Express/2019/2022/Docker
- [ ] (Opsiyonel) `dotnet tool install --global dotnet-ef --version 8.0.11`
- [ ] (Opsiyonel) `sqlcmd` veya SSMS

Hızlı yol: PowerShell'de repo kökünde

```powershell
.\scripts\verify-sqlserver.ps1
```

Bu betik sırasıyla .NET/EF araçlarını kontrol eder, Release derler, migration'ı verilen bağlantı
dizesine uygular, tablo/FK/CHECK/migration sayılarını sorgular, uygulamayı `http://127.0.0.1:5082`
üzerinde başlatıp `/Account/Login` ve korumalı sayfa yönlendirmesini doğrular. Yönetici şifresi her
oturum için rastgele üretilir ve `Seed__AdminPassword` ortam değişkeniyle uygulamaya verilir
(ekranda yazılır; not alın).

Farklı bir örnek (named instance / tam SQL Server):

```powershell
.\scripts\verify-sqlserver.ps1 -ConnectionString "Server=localhost\SQLEXPRESS;Database=CarRentalPortalDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
```

## 1. Bağlantı dizesi kontrolü

`src/CarRentalPortal/appsettings.json` → `ConnectionStrings:DefaultConnection`:

| Ortam | Değer |
|---|---|
| LocalDB (varsayılan) | `Server=(localdb)\MSSQLLocalDB;Database=CarRentalPortalDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True` |
| SQL Server Express | `Server=localhost\SQLEXPRESS;Database=CarRentalPortalDb;Trusted_Connection=True;TrustServerCertificate=True` |
| Docker / SQL login | `Server=localhost,1433;Database=CarRentalPortalDb;User Id=sa;Password=***;TrustServerCertificate=True;MultipleActiveResultSets=True` |

- [ ] `UseInMemory` **false** (varsayılan). Test için geçici InMemory isterseniz ortam değişkeni:
      `$env:UseInMemory="true"` — kalıcı veri beklemeyin.
- [ ] Bağlantı dizesinde gerçek şifre repoya yazılmıyor; yalnız yerel demo `docker-compose.sqlserver.yml` içinde örnek `sa` şifresi var.
- [ ] LocalDB kapalıysa: `sqllocaldb start MSSQLLocalDB` (veya `sqllocaldb create MSSQLLocalDB`).

## 2. Migration'ın gerçek SQL Server'a uygulanması

```powershell
dotnet ef database update -p src/CarRentalPortal --connection "<baglanti-dizesi>"
dotnet ef migrations list -p src/CarRentalPortal
```

Beklenen migration zinciri (3 adet, şu sırayla):

1. `InitialCreate` — İş tabloları: `Brands`, `Categories`, `Vehicles`, `Customers`, `Rentals` (5 tablo)
2. `AddAspNetIdentity` — Identity tabloları (7 adet) + `AppUser` ek alanları → toplam **12 tablo**
3. `CustomerAccountLink` — `Customers.AppUserId` kolonu + FK (Restrict) + indeks

- [ ] `__EFMigrationsHistory` tablosunda 3 kayıt var.
- [ ] Uygulama açılışta SQL modunda **yalnız** `Database.MigrateAsync()` çağırır (`EnsureCreated` yalnız InMemory'de).
- [ ] Alternatif: SSMS'te `db/01_create_database.sql` (idempotent) çalıştırılabilir; migration geçmişiyle çakışmaz.

## 3. Şema ve kısıt doğrulaması (SSMS / sqlcmd)

```sql
SELECT name FROM sys.tables ORDER BY name;                      -- 12 tablo
SELECT COUNT(*) AS fk FROM sys.foreign_keys;                    -- FK sayısı
SELECT name FROM sys.check_constraints;                         -- CK_Rentals_Dates, CK_Rentals_Total
SELECT * FROM __EFMigrationsHistory ORDER BY MigrationId;       -- 3 satır
SELECT * FROM AspNetUsers;                                      -- admin + kayıtlı kullanıcılar, PasswordHash dolu
```

Beklenen 12 tablo:

`AspNetRoleClaims, AspNetRoles, AspNetUserClaims, AspNetUserLogins, AspNetUserRoles, AspNetUserTokens, AspNetUsers, Brands, Categories, Customers, Rentals, Vehicles`

Kritik kısıtlar/indeksler:

- [ ] `CK_Rentals_Dates`: `EndDate > StartDate`
- [ ] `CK_Rentals_Total`: `TotalPrice >= 0`
- [ ] `Rentals(VehicleId, StartDate, EndDate)` indeksi
- [ ] `Vehicles.Plate` UNIQUE; `Brands.Name` UNIQUE; `Categories.Name` UNIQUE
- [ ] `Rentals.VehicleId` / `Rentals.CustomerId` FK `DeleteBehavior.Restrict` (araç/müşteri, kiralama varken silinemez → panelde açıklayıcı hata)
- [ ] `Customers.AppUserId` → `AspNetUsers.Id` nullable FK `Restrict` + indeks

## 4. Açılış, seed ve yönetici hesabı

- [ ] F5 (veya `dotnet run --project src/CarRentalPortal`); konsolda Entity Framework migration logları hatasız.
- [ ] Seeder rolleri (`Admin`, `User`), `admin` hesabını ve örnek marka/kategori/araç/müşteri/kiralama verilerini oluşturur; ikinci açılışta çoğaltmaz (idempotent).
- [ ] Yönetici şifresi `Seed:AdminPassword` / ortam değişkeni `Seed__AdminPassword`'ten okunur; boşsa **demo için** `admin`'dir ve her açılışta o değere çekilir. Doluysa her açılışta o değere çekilir.
- [ ] `admin` kullanıcısı `AspNetUsers` tablosunda ve `AspNetUserRoles`'ta `Admin` rolünde.
- [ ] Kayıtlı her yeni kullanıcı `User` rolündedir; `IsActive=false` yapılan kullanıcı giriş yapamaz ve açık oturumu en geç ~1 dakikada düşer (SecurityStampValidator 1 dk).

## 5. İşlevsel test matrisi (gerçek SQL Server üzerinde)

### 5.1 Genel arayüz (anonim)

- [ ] `/` 200 — hero, öne çıkan araçlar, sayaçlar (araç/marka/kategori)
- [ ] `/Catalog` 200 — marka, kategori, metin, tarih filtresi; müsait araçlar önce
- [ ] `/Catalog/Details/{id}` 200 — tarih değişince AJAX kutusu "Bu tarihlerde müsait. (3 gün)" + tutar; dolu tarihte sarı uyarı ve buton pasif
- [ ] `/Vehicles` anonim → 302 `/Account/Login?ReturnUrl=%2FVehicles`
- [ ] `/Catalog/CheckAvailability?id&start&end` anonim → JSON `available/totalPrice`; geçmiş tarih → `available:false` + mesaj

### 5.2 Kayıt / giriş / roller (Identity)

- [ ] `/Account/Register` yeni kullanıcı → `User` rolü, otomatik giriş, `/`'a yönlenir
- [ ] Aynı kullanıcı adıyla ikinci kayıt → doğrulama hatası
- [ ] `/Account/Login` yanlış şifre → genel hata mesajı; 10 hatalı denemeden sonra 5 dk kilit (lockout) mesajı
- [ ] Login/register POST'larına 1 dakikada 5'ten fazla istek → HTTP 429 (IP başına hız sınırı; beklenen davranış)
- [ ] `User` rolüyle `/Vehicles`, `/Users`, `/Dashboard` → `/Account/AccessDenied`
- [ ] `/Users` (Admin) → rol ver/al, hesabı etkin/devre dışı bırak; `admin` hesabı korunur (rolü alınamaz, pasifleştirilemez)
- [ ] Rol değişikliği/pasifleştirme sonrası kullanıcının açık sekmesi en geç ~1 dakikada düşer

### 5.3 Kiralama / rezervasyon akışı

- [ ] Girişli kullanıcı `/Catalog/Details/{id}` → tarih+telefon ile "Talep gönder" → `/Reservations`'ta `Rezerve`, `Customers.AppUserId` bağlı kayıt oluşur
- [ ] İkinci talep aynı müşteri kaydını günceller (mükerrer Customer oluşmaz)
- [ ] Başka kullanıcı aynı araç+tarih → "Seçilen araç bu tarih aralığında dolu." (sunucu reddi)
- [ ] Geçmiş tarih / bitiş ≤ başlangıç / 365 günden uzun → doğrulama hatası
- [ ] Bakımdaki araç → "Araç bakımda olduğu için kiralanamaz."
- [ ] Kullanıcı yalnız kendi rezervasyonlarını listede görür; başkasınınki `/Reservations/Cancel` → `AccessDenied`
- [ ] Kendi `Rezerve` kaydını iptal → durum "İptal", admin bildirimi; araçta başka etkin kiralama yoksa durum "Müsait" olur

### 5.4 Yönetim paneli (Admin)

- [ ] `/Dashboard` 200 — istatistik kartları ve listeler
- [ ] `/Vehicles`, `/Brands`, `/Categories`, `/Customers`, `/Rentals` CRUD çalışır
- [ ] Araç ekle: boş plaka → doğrulama hatası (500 yok); aynı plaka farklı büyük/küçük harfle → "Bu plaka zaten kayıtlı."
- [ ] Kiralama ekle/düzenle: geçersiz müşteri/araç → doğrulama/404 (500 yok, tutar 0'a düşmez); toplam tutar sunucuda hesaplanır
- [ ] Kiralama iptal/silme sonrası araç durumu etkin kiralamalara göre güncellenir (`Rented` ↔ `Available`; `Maintenance` korunur)
- [ ] AJAX durum anahtarı (`POST /Vehicles/ToggleStatus/{id}`) → JSON `ok/status/statusText`; kirada/bakımdaki araçta ret halinde anahtar görseli geri döner
- [ ] AJAX admin müsaitlik (`GET /Rentals/CheckAvailability?...`) → dolu/boş/geçmiş senaryoları
- [ ] İlgili bir kaydı silmeye çalışmak (araç/müşteri) → açıklayıcı hata, 500 yok

### 5.5 SignalR canlı bildirim

- [ ] Admin panel açıkken ikinci tarayıcıda yeni üye kaydı → çan sayacı +1, toast, liste "Yeni üye"
- [ ] Müşteri kiralama talebi → "Yeni kiralama talebi" bildirimi; kullanıcı kendi rezervasyonunu iptal edince "Kiralama iptal edildi"
- [ ] Araç durumu değişimi → bildirim
- [ ] "Tümünü okundu say" tüm açık admin sekmelerinde rozeti sıfırlar
- [ ] Admin olmayan kullanıcı `/notificationHub/negotiate` → red (403/302 AccessDenied/Login)
- [ ] Sayfa yenilenmeden güncellenir; tarayıcı konsolunda hata yok

### 5.6 Veritabanı gezgini

- [ ] `/Database` (Admin) → tablo listesi + satır sayıları + migration geçmişi açılır (SQL Server modunda gerçek veri)
- [ ] Tablo detayında en fazla 50 satır; `AspNetUsers` içinde `PasswordHash`, `SecurityStamp`, `ConcurrencyStamp` değerleri `•••` maskeli
- [ ] InMemory modunda açıklayıcı bilgi (500 yok)

## 6. HTTP duman testini SQL Server'a karşı koşma (opsiyonel)

`scripts/verify-http.py` her çalıştırmada rastgele kullanıcı kaydettiği için bunu **test veritabanına** karşı koşun; istemezseniz adım 5'teki elle senaryolar yeterlidir.

```powershell
$env:ConnectionStrings__DefaultConnection = "<baglanti-dizesi>"
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://127.0.0.1:5411"
dotnet run --project src/CarRentalPortal --no-launch-profile   # 1. terminal
python scripts/verify-http.py http://127.0.0.1:5411            # 2. terminal
```

Yönetici şifresi `admin`'den farklıysa: `$env:CRP_ADMIN_PASS` (betik `CRP_ADMIN_PASS` okur).

## 7. Bilinen sorun giderme

| Belirti | Olası neden / çözüm |
|---|---|
| Açılışta "Veritabanı hazırlığı başarısız" + `SqlException` | SQL Server/LocalDB kapalı veya bağlantı dizesi yanlış. `sqllocaldb start MSSQLLocalDB`; SSMS'te bağlanmayı dene. |
| `Cannot open database "CarRentalPortalDb"` | İlk açılış migration'ı henüz uygulanmamış ya da kullanıcının `CREATE DATABASE` yetkisi yok; `dotnet ef database update` çalıştır. |
| `PendingModelChangesWarning` / model uyuşmazlığı | Yeni model değişikliğinden sonra migration eklenmemiş: `dotnet ef migrations add <Ad>`. |
| Login formunda aniden "Çok fazla deneme" / HTTP 429 | Hız sınırı: login/register POST'u IP başına 5/dk. 1 dakika bekle. |
| Yeni kullanıcı / admin giremiyor | 10 hatalı denemeden sonra 5 dk kilit; bekle veya Identity lockout süresi dolmalı. |
| Görseller veya şablon bozuk | `wwwroot/img/cars/*.svg` ve `wwwroot/lib/sb-admin-2/` repo ile gelir; statik dosyaların kopyalandığından emin ol (`dotnet publish`). |
| SignalR bağlanmıyor | Sağ üst çan admin panelindeyken dene; hub yalnız `Admin` rolüne açık. Konsolda 302/403 görürsen normaldir (yetkisiz). |
| Docker/Coolify üzerinde HTTPS'te çerez/erişim sorunu | Ters proxy'nin `X-Forwarded-Proto` gönderdiğinden emin ol; `UseForwardedHeaders` etkin. |

## 8. Sonuç kaydı

| Bölüm | Sonuç (PASS/FAIL) | Not / ekran görüntüsü |
|---|---|---|
| 2. Migration | | |
| 3. Şema | | |
| 4. Açılış + seed | | |
| 5.1 Genel arayüz | | |
| 5.2 Identity + roller | | |
| 5.3 Kiralama akışı | | |
| 5.4 Yönetim paneli | | |
| 5.5 SignalR | | |
| 5.6 `/Database` | | |
| 6. HTTP betiği (opsiyonel) | | |

**Tarih / test eden:** ______________

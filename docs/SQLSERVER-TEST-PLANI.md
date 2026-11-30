# Gerçek SQL Server test planı (Windows)

> Bu ortamda (Linux, Docker yetkisi yok, SQL Server yok) **gerçek SQL Server'a karşı test yapılmadı**.
> Aşağıdaki adımlar Windows makinesinde 10–15 dakikada tamamlanır ve sonuçlar kanıt olarak not edilir.

## 0. Ortam kontrolü

```powershell
dotnet --list-sdks                     # 8.0.x görünmeli
sqllocaldb info                        # MSSQLLocalDB görünmeli
sqllocaldb start MSSQLLocalDB
```

LocalDB yoksa: Visual Studio Installer → "ASP.NET and web development" iş yükü (LocalDB dahil) veya SQL Server Express kur.

## 1. Bağlantı dizesi

`src/CarRentalPortal/appsettings.json` → `DefaultConnection`

| Ortam | Değer |
|---|---|
| LocalDB | `Server=(localdb)\MSSQLLocalDB;Database=CarRentalPortalDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True` |
| SQL Express | `Server=localhost\SQLEXPRESS;Database=CarRentalPortalDb;Trusted_Connection=True;TrustServerCertificate=True` |
| Docker | `Server=localhost,1433;Database=CarRentalPortalDb;User Id=sa;Password=<sifre>;TrustServerCertificate=True` |

## 2. Migration'ın gerçek SQL Server'a uygulanması

```powershell
# EF aracı (bir kez)
dotnet tool install --global dotnet-ef --version 8.0.11

# Migration uygula
dotnet ef database update -p src/CarRentalPortal

# Ya da doğrulama betiği (derleme + migration + şema + HTTP kontrolü)
.\scripts\verify-sqlserver.ps1
```

**Beklenen çıktı:** `Applying migration '20261129165428_InitialCreate'.` → `Done.`

SSMS'te doğrulama:

```sql
SELECT name FROM sys.tables ORDER BY name;
-- Brands, Categories, Customers, Rentals, Users, Vehicles, __EFMigrationsHistory

SELECT name, parent_object_id FROM sys.foreign_keys;          -- 4 FK
SELECT name, definition FROM sys.check_constraints;            -- CK_Rentals_Dates, CK_Rentals_Total
SELECT MigrationId FROM __EFMigrationsHistory;                 -- 20261129165428_InitialCreate
SELECT COUNT(*) AS kullanici FROM Users;                       -- 1 (admin)
SELECT COUNT(*) AS arac FROM Vehicles;                         -- 7
```

## 3. Uygulamayı çalıştır

```powershell
$env:CRP_ADMIN_PASSWORD="<kendi-guvenli-sifreniz>"
dotnet run --project src/CarRentalPortal
# veya Visual Studio: F5
```

Konsolda rastgele şifre uyarısı **çıkmamalı** (çünkü CRP_ADMIN_PASSWORD verildi).

## 4. CRUD + AJAX test matrisi (gerçek DB)

| # | Adım | Beklenen | Sonuç |
|---|---|---|---|
| 1 | Oturum yokken `/Vehicles` | 302 → `/Account/Login?ReturnUrl=%2FVehicles` | ☐ |
| 2 | `admin` + yanlış şifre | "Kullanıcı adı veya şifre hatalı." | ☐ |
| 3 | `admin` + doğru şifre | Dashboard, 7 araç / 4 kiralama / 4 müşteri | ☐ |
| 4 | Araçlar → Yeni araç (plaka `34 TST 001`) | Listede görünür; `Vehicles` tablosunda 8 satır | ☐ |
| 5 | Aynı plakayı tekrar ekle | "Bu plaka zaten kayıtlı." | ☐ |
| 6 | Araç düzenle → fiyat 1500 | Satırda ₺1.500 | ☐ |
| 7 | Satırdaki AJAX anahtarı | Rozet anında "Bakımda", sayfa yenilenmiyor; `Vehicles.Status=2` | ☐ |
| 8 | Müşteri ekle | Listede görünür | ☐ |
| 9 | Kiralama ekle (boş araç, +40 gün) | Kaydedilir; tutar = gün × günlük fiyat | ☐ |
| 10 | Aynı araca çakışan tarih | "Seçilen araç bu tarih aralığında dolu." | ☐ |
| 11 | Kiralama formunda tarih değiştir (AJAX) | Kutu yeşil/kırmızı; tutar otomatik | ☐ |
| 12 | Geçmiş tarih | "Geçmiş tarih seçilemez." | ☐ |
| 13 | Kiralama iptal | Durum "İptal", araç "Müsait" | ☐ |
| 14 | İlişkili marka silme | "Bu markaya bağlı araçlar var." | ☐ |
| 15 | Çıkış → `/Vehicles` | 302 → login | ☐ |
| 16 | SQL ile kontrol | `SELECT COUNT(*) FROM Rentals;` artmış olmalı | ☐ |

### SQL doğrulama örnekleri

```sql
-- Çakışma engeli sonrası kayıt oluşmadı mı?
SELECT COUNT(*) FROM Rentals WHERE VehicleId=5 AND StartDate='2026-12-05';

-- AJAX durum değişimi
SELECT Plate, Status FROM Vehicles WHERE Plate='34 TST 001';

-- Kiralama tutarı tutarlı mı?
SELECT r.Id, r.TotalPrice, DATEDIFF(day, r.StartDate, r.EndDate) * v.DailyPrice AS Beklenen
FROM Rentals r JOIN Vehicles v ON v.Id = r.VehicleId
WHERE r.TotalPrice <> DATEDIFF(day, r.StartDate, r.EndDate) * v.DailyPrice;   -- 0 satır olmalı
```

## 5. Temizlik / sıfırlama

```powershell
dotnet ef database drop -p src/CarRentalPortal --force
dotnet ef database update -p src/CarRentalPortal
```

## 6. Sık karşılaşılan hatalar

| Hata | Çözüm |
|---|---|
| `Cannot open database` / login failed | LocalDB başlat: `sqllocaldb start MSSQLLocalDB`; bağlantı dizesini kontrol et |
| `There is already an object named 'X'` | Migration geçmişi bozulmuş: DB'yi drop edip `database update` |
| `dotnet ef` bulunamadı | `dotnet tool install --global dotnet-ef --version 8.0.11`, PATH'e `%USERPROFILE%\.dotnet\tools` |
| HTTPS uyarısı | `dotnet dev-certs https --trust` |

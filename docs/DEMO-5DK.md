# 5 dakikalık uygulama gösterimi

> Hazırlık: uygulama açık, `admin` ile giriş yapılmış, ikinci bir sekmede SQL Server (SSMS) hazır.

| Süre | Adım | Ne gösterilir |
|---|---|---|
| 0:00–0:30 | **Giriş** | Çıkış yap → `/Vehicles`'a git → login'e atıldığını göster. `admin` + şifre ile gir. |
| 0:30–1:15 | **Dashboard** | 4 KPI (araç, aktif kiralama, müşteri, ciro), son kiralamalar tablosu, marka dağılımı. "Veriler SQL Server'dan geliyor" de. |
| 1:15–2:15 | **Araç CRUD** | Araçlar → filtrele → **Yeni araç** ekle (`34 TST 001`) → listede görünür → düzenle (fiyat değiştir) → **AJAX anahtarı** ile Müsait/Bakımda değiştir: **sayfa yenilenmiyor**. |
| 2:15–3:30 | **Kiralama + çakışma** | Kiralamalar → Yeni kiralama → araç + tarih seç: **AJAX müsaitlik kutusu** yeşil, tutar otomatik. Aynı araca çakışan tarih ver → kırmızı uyarı. Kaydet'e bas → sunucu da reddeder. |
| 3:30–4:15 | **Marka/Kategori/Müşteri** | Markalar → ilişkili markayı silmeye çalış → "Bu markaya bağlı araçlar var." Müşteri ekle → listede görünür. |
| 4:15–4:45 | **Veritabanı kanıtı** | SSMS: `SELECT COUNT(*) FROM Vehicles;` ve `SELECT * FROM __EFMigrationsHistory;` — migration uygulanmış, kayıtlar gerçek. |
| 4:45–5:00 | **Kapanış** | Repository Pattern + ViewModel ayrımı + Cookie Auth + AJAX tek cümleyle; GitHub repo adresi. |

## Olası sorulara hazır cevaplar
- **Repository nerede?** `Repositories/IRepository.cs` + `VehicleRepository`, `RentalRepository`; controller'lar DbContext'i doğrudan kullanmaz.
- **ViewModel neden?** `Models/` tablo eşlemesi, `ViewModels/` ekran sözleşmesi + doğrulama.
- **Çakışma nasıl?** `StartA < EndB && StartB < EndA` (iptal/tamamlanmış hariç) → AJAX + POST + DB CHECK.
- **AJAX nerede?** `wwwroot/js/admin.js`: `toggleVehicleStatus`, `checkRentalAvailability`.
- **Şifre?** PBKDF2-SHA512 hash; düz metin yok; şifre `CRP_ADMIN_PASSWORD` ile verilir, verilmezse rastgele üretilip bir kez loglanır.

## Yedek plan (DB açılmazsa)
`db/01_create_database.sql` betiğini SSMS'te göster + migration dosyasını (`Migrations/…_InitialCreate.cs`) aç, modelin nasıl DDL'e dönüştüğünü anlat; uygulamayı `UseInMemory=true` ile çalıştırıp CRUD/AJAX'ı yine göster (bunun test amaçlı olduğunu belirt).

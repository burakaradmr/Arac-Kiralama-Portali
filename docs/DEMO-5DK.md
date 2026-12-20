# 5 dakikalık uygulama gösterimi

> Hazırlık: uygulama açık, `admin` ile `/Dashboard` açık; ikinci sekmede gizli/anonim pencere. (Opsiyonel: SSMS'te `CarRentalPortalDb`.)

| Süre | Adım | Ne gösterilir |
|---|---|---|
| 0:00–0:25 | **Giriş** | Anonim pencerede `/Vehicles`'a git → login'e atıldığını göster. Ana sayfa `/` → genel vitrin (hero, öne çıkan araçlar). |
| 0:25–1:00 | **Vitrin + AJAX müsaitlik** | `/Catalog`: marka/kategori/tarih filtresi → müsait araçlar önce. Bir araç → **İncele** → tarih değiştir; **AJAX kutusu** yeşil "Bu tarihlerde müsait. (3 gün)" ve tutar anında; dolu tarih seç → kırmızı/uyarı. |
| 1:00–1:35 | **Kayıt + SignalR** | Anonim pencerede **Kayıt ol** (`ali` / 12345) → yönetici paneli sekmesine geç: **çan sayacı** arttı, sağ üstte toast "Yeni üye", açılır listede "Yeni üye · Ali … kayıt oldu." (sayfa yenilenmedi). |
| 1:35–2:15 | **Kiralama talebi** | Kullanıcı olarak araç detayında formu doldur (tarih, telefon) → **Talep gönder** → "Rezervasyonlarım"da "Rezerve" kartı. Yönetici panelinde ikinci SignalR bildirimi: "Yeni kiralama talebi …". |
| 2:15–3:00 | **Admin / Rentals** | `/Rentals` → yeni talep listede `Rezerve`; düzenle → durum `Devam ediyor` yap. Çakışan tarihle ikinci kayıt dene → "Seçilen araç bu tarih aralığında doludur." (AJAX + sunucu). |
| 3:00–3:35 | **Admin / Vehicles** | `/Vehicles` → **AJAX anahtarı** ile Müsait ↔ Bakımda (rozet anında, sayfa yenilenmez); bakımdaki araca müşteri tarafında talep → "Araç bakımda olduğu için kiralanamaz." Araç CRUD (yeni plaka, düzenle, silme engeli). |
| 3:35–4:05 | **Rol yönetimi** | `/Users` → yeni kullanıcıya **Admin** rolü ver/al, hesabı devre dışı bırak; ana `admin` koruması. Kullanıcı `User` rolüyle `/Vehicles`'a girince **Erişim reddedildi**. |
| 4:05–4:35 | **Veritabanı kanıtı** | `/Database` ekranı (tablolar, satır sayıları, migration geçmişi) + (varsa) SSMS `SELECT COUNT(*) FROM Rentals;`. |
| 4:35–5:00 | **Kapanış** | Repository Pattern (hoca düzeni) + AutoMapper + Identity/roller + AJAX + `BookingService` tek kural + SignalR; GitHub repo adresi; 13 tablo/migration özet. |

## Olası sorulara hazır cevaplar
- **Repository nerede?** `Repositories/GenericRepository.cs` + `VehicleRepository`, `RentalRepository` vb.; controller'lar DbContext'i doğrudan kullanmaz.
- **ViewModel neden?** `Models/` tablo eşlemesi, `ViewModels/` ekran sözleşmesi + doğrulama.
- **Çakışma nasıl?** `StartA < EndB && StartB < EndA` (iptal/tamamlanmış hariç), `BookingService` tek nokta → AJAX + POST + DB CHECK.
- **AJAX nerede?** `admin.js`: `toggleVehicleStatus`, `checkRentalAvailability`; `public.js`: `/Catalog/CheckAvailability`.
- **Şifre?** Identity password hasher (PBKDF2-SHA512); demo `admin/admin` bilinçli; gerçek kullanımda değiştirilmeli.
- **SignalR?** `NotificationHub` (`[Authorize(Roles="Admin")]`) → `admins` grubu; `NotificationFeed` son 25 bildirim; `NotificationPublisher` yayınlar; `notifications.js` çan + toast.

## Yedek plan (DB açılmazsa)
`db/01_create_database.sql` betiğini SSMS'te göster + `Migrations/` dosyalarını aç, modelin nasıl DDL'e dönüştüğünü anlat; uygulamayı `UseInMemory=true` ile çalıştırıp vitrin, talep, SignalR ve AJAX'ı yine göster (bunun test amaçlı olduğunu belirt). InMemory'de veriler restart'ta sıfırlanır.

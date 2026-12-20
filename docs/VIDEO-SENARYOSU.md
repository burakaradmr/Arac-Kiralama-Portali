# Video Çekim Senaryosu — Araç Kiralama Portalı

> Süre hedefi: **4:45** (5:00 sınırı). Seslendirme ~655 kelime, 150 kelime/dk (saf konuşma ~4:20, kartlar ve duraklamalarla ~4:45).
> Çekime başlamadan önce bölüm C'deki kontrol listesi işaretlenmeli.

---

## A. Seslendirme metni

**Başlık kartı (video başı):** Adın Soyadın · Öğrenci numaran

**1. Giriş**
Merhaba, ben [Adın Soyadın]. Bu videoda İnternet Programcılığı dersinde hazırladığım Araç Kiralama Portalı'nı tanıtacağım. Uygulama ASP.NET Core MVC ile .NET 8 üzerinde geliştirildi; veritabanı olarak SQL Server, veri erişimi için Entity Framework Core Code First kullanıldı. Portalda iki yüz var: müşterilerin araçlara bakıp kiralama talebi gönderdiği genel arayüz ve yöneticilerin her şeyi izlediği yönetim paneli.

**2. Ana sayfa ve yetki**
Ana sayfa, misafirlerin ilk gördüğü vitrin. Üstte tarihli arama kartı, altında öne çıkan araçlar ve üç adımda kiralama anlatımı var. Üye olmadan buraya ve araç kataloğuna herkes bakabiliyor. Yönetim sayfaları ise farklı çalışıyor: tarayıcı adresine araçlar sayfasını yazdığımda beni giriş ekranına yönlendiriyor, çünkü o sayfalar yalnızca Admin rolündeki kullanıcılara açık. Şimdi yönetici hesabıyla giriş yapıyorum. Panelde araç, müşteri ve kiralama sayıları, marka dağılımı ve son kiralamalar tek ekranda duruyor.

**3. Vitrin ve Ajax**
Şimdi araç vitrinine bakalım. Burada marka, kategori, isimle arama ve tarih aralığına göre filtreleme var; seçilen tarihlerde boş olan araçlar üstte, müsaitlik rozetleriyle listeleniyor. Kartlarda fiyat, yıl ve marka bilgisi de yer alıyor. Bir aracın detayına giriyorum. Tarihleri seçtiğim anda sayfa yenilenmeden, Ajax isteğiyle hem müsaitlik durumu hem de toplam tutar ekranda beliriyor. Aynı araca dolu bir tarih seçtiğimde sistem bunu hemen uyarıyla bildiriyor. Sayfalar Bootstrap ile hazırlandığı için telefon ekranında da aynı düzen çalışıyor.

**4. Kayıt ve canlı bildirim**
Sıra müşteri tarafında. Gizli pencerede yeni bir hesap açıyorum. Kayıt olan kullanıcı otomatik olarak User rolünü alıyor ve giriş yapmış oluyor. Bu sırada yönetici paneline bakın: sayfayı yenilemedim, ama sağ üstteki çan sayacı arttı ve yeni üye bildirimi göründü. Bunu SignalR ile yaptım; Admin rolündeki her açık panel bildirimi anında alıyor. Aynı bildirim yeni talep ve iptal işlemlerinde de geliyor.

**5. Kiralama talebi**
Giriş yapan müşteri, araç detayındaki formdan kiralama talebi gönderiyor. Tarihleri ve telefon numarasını girip gönderiyorum; istenirse ehliyet numarası ve kısa bir not da eklenebiliyor. Telefon biçimi yanlışsa ya da tarih geçmişteyse form hata veriyor ve kayıt oluşmuyor. Doğrulamadan geçen talebin tutarı da sunucuda gün sayısıyla günlük fiyat çarpılarak yeniden hesaplanıyor. Talep Rezerve durumunda kaydediliyor ve beni Rezervasyonlarım sayfasına yönlendiriyor. Müşteri yalnızca kendi rezervasyonlarını görüyor. Yönetici panelinde de ikinci bildirim geldi: yeni bir kiralama talebi var.

**6. Kiralamaları yönetme**
Yönetici olarak kiralama listesine geçiyorum. Yeni talep burada Rezerve durumunda bekliyor. Düzenleyip durumunu Devam ediyor yapıyorum ve aracın durumu buna göre otomatik güncelleniyor. Kiralanma, tamamlanma ve iptal durumlarını da buradan yönetebiliyorum. Müşteri de Rezervasyonlarım sayfasından kendi kaydını iptal edebiliyor. Aynı araç için çakışan bir tarih denediğimde ise sistem kaydı kabul etmiyor. Bu kontrolü hem tarayıcı tarafında hem de sunucuda çalıştırıyorum; yani formu atlatmak mümkün değil. Kuralın tamamı tek bir yerde, BookingService sınıfında duruyor.

**7. Araç yönetimi**
Araçlar sayfasında listeleme, ekleme, düzenleme ve silme işlemleri var. Listedeki her araç için plaka, günlük fiyat, yıl ve kategori bilgisi görünüyor. Aynı plaka iki kez kaydedilemiyor. Durum anahtarına bastığımda araç sayfa yenilenmeden Bakımda moduna geçiyor. Bakımdaki bir araç için müşteri tarafından gelen talep sunucuda reddediliyor; hangi tarihi seçerse seçsin.

**8. Rol yönetimi**
Kullanıcılar sayfasında rol yönetimi var. Bir kullanıcıya Admin rolü verebilir ya da rolünü geri alabilirim; hesabı etkinleştirip devre dışı bırakabiliyorum. Ana yönetici hesabı buradan değiştirilemiyor. Roller veritabanında Identity'nin kendi tablolarında tutuluyor. Bir hesabı devre dışı bıraktığımda açık oturumu da kısa süre içinde kapanıyor. Normal bir kullanıcı, tarayıcıdan yönetim sayfasını açmak isterse Erişim Engellendi sayfasıyla karşılaşıyor.

**9. Veritabanı**
Veritabanı sayfası, uygulamadaki kayıtların gerçekten veritabanında tutulduğunu gösteriyor. Tabloları ve satır sayılarını görebiliyorum, bir tabloyu açıp kayıtlara bakabiliyorum. Bu ekran salt okunur ve şifre gibi hassas alanlar gizleniyor. Tablolar arasındaki ilişkiler yabancı anahtarlarla kuruluyor; bir kiralamanın hangi araca ve hangi müşteriye ait olduğu buradan izlenebiliyor. Tarih sırası ve tutar için ayrıca kontrol kısıtları da var.

**10. Kapanış**
Kısaca mimariden bahsedeyim. Veritabanı işlemleri Repository Pattern ile yapılıyor; controller'lar doğrudan DbContext kullanmıyor. Modeller ve ViewModeller birbirinden ayrı, eşlemeler AutoMapper ile yapılıyor. Üyelik ve rol sistemi ASP.NET Core Identity; şifreler hash'lenerek saklanıyor. Tüm formlarda doğrulama ve CSRF koruması var. Ajax ile sayfa yenilenmeden çalışan üç ayrı işlem bulunuyor. Yönetim paneli SB Admin 2 şablonuyla, müşteri arayüzü kendi yazdığım stillerle hazırlandı. Veritabanı üç migration ile oluşturuluyor ve uygulama açılırken örnek verilerle birlikte hazırlanıyor. Kodlara GitHub'daki proje sayfasından ulaşabilirsiniz. Ben [Adın Soyadın], öğrenci numaram [Öğrenci numaran]. Beni dinlediğiniz için teşekkür ederim.

**Kapanış kartı (video sonu):** Adın Soyadın · Öğrenci numaran

---

## B. Çekim planı (saniye aralıklı)

Pencere kısaltmaları: **[Y]** = normal pencere, `admin` ile giriş açık · **[M]** = gizli pencere, müşteri (oturum yok).

| Zaman | Ekran / yol | Odak ne yapıyor | Seslendirme |
|---|---|---|---|
| 0:00–0:05 | Başlık kartı | Kart ekranda durur | — |
| 0:05–0:27 | `/` [M] | Kart biter, ana sayfa; yavaşça yukarıdan aşağı kaydır | 1. "Merhaba, ben …" |
| 0:27–0:38 | `/` [M] | Arama kartı, öne çıkan araçlar, üç adım bölümü | 2. "Ana sayfa, misafirlerin …" |
| 0:38–0:49 | [M] adres çubuğuna `/Vehicles` → `/Account/Login?ReturnUrl=…` | Adres yazılır, giriş ekranına düşer | 2. "Yönetim sayfaları ise farklı çalışıyor …" |
| 0:49–0:55 | `/Account/Login` [Y] → `/Dashboard` | `admin` / `admin` ile giriş; panel kartları, marka dağılımı | 2. "Şimdi yönetici hesabıyla giriş yapıyorum …" |
| 0:55–1:10 | `/Catalog` [M] | Filtre çubuğunda marka veya tarih seç; liste yenilenir, rozetler görünür | 3. "Şimdi araç vitrinine bakalım …" |
| 1:10–1:27 | `/Catalog/Details/4` [M] | Tarih seç → yeşil müsaitlik kutusu + tutar; tarihi kaydır → dolu uyarısı | 3. "Bir aracın detayına giriyorum …" |
| 1:27–1:41 | `/Account/Register` [M] | Form doldurulur, **Kayıt ol** | 4. "Sıra müşteri tarafında …" |
| 1:41–1:57 | `/Dashboard` [Y] | Pencere değişir, **sayfa yenilenmez**; çan rozeti + sağ üstteki toast + liste | 4. "Bu sırada yönetici paneline bakın …" |
| 1:57–2:07 | `/Reservations/Create` [M] | Araç seçilir, tarih ve telefon doldurulur | 5. "Giriş yapan müşteri …" |
| 2:07–2:17 | `/Reservations` [M] | **Talep gönder** → "Rezerve" rozetli kart ve tutar | 5. "Doğrulamadan geçen talebin tutarı …" |
| 2:17–2:28 | `/Dashboard` [Y] | Çan sayacı bir daha artar, "Yeni kiralama talebi" toast'ı | 5. "Yönetici panelinde de ikinci bildirim geldi …" |
| 2:28–2:44 | `/Rentals` → `/Rentals/Edit/{id}` [Y] | Yeni "Rezerve" satırı; düzenle → durum **Devam ediyor** → kaydet | 6. "Yönetici olarak kiralama listesine geçiyorum …" |
| 2:44–2:57 | `/Rentals/Create` [Y] | Aynı araç, aynı tarihler → "bu tarih aralığında dolu" uyarısı | 6. "Aynı araç için çakışan bir tarih denediğimde …" |
| 2:57–3:09 | `/Vehicles` [Y] | Liste üzerinde kısa geçiş | 7. "Araçlar sayfasında …" |
| 3:09–3:16 | `/Vehicles` → `/Reservations/Create` [M] | [Y]'de bir satırda **durum anahtarı** → "Bakımda"; [M]'de aynı araç için talep → "Araç bakımda olduğu için kiralanamaz." | 7. "Durum anahtarına bastığımda …" |
| 3:16–3:31 | `/Users` [Y] | Yeni üyenin satırı: rol ver/al, **Pasif yap** düğmeleri; `admin` satırında koruma | 8. "Kullanıcılar sayfasında rol yönetimi var …" |
| 3:31–3:38 | `/Vehicles` [M] | Adres yazılır → `/Account/AccessDenied` | 8. "Normal bir kullanıcı …" |
| 3:38–4:00 | `/Database` → `/Database/Table/Rentals` [Y] | Tablo listesi, satır sayıları; Rentals tablosunda yeni kayıt | 9. "Veritabanı sayfası …" |
| 4:00–4:26 | `/Database` [Y] | Ekran sabit kalır; anlatım | 10. "Kısaca mimariden bahsedeyim …" |
| 4:26–4:32 | GitHub repo sayfası [Y] | README görünür | 10. "Kodlara GitHub'daki proje sayfasından …" |
| 4:32–4:45 | Kapanış kartı | Adın Soyadın · Öğrenci numaran | 10. "Ben [Adın Soyadın] …" |

**Zaman kazandıran notlar**
- Tarihleri elle yazmak yerine takvimden seç; 3 günlük aralık kullan (tutar "3 gün × günlük fiyat" olarak görünür).
- Uyarı çıktıktan sonra 2 sn bekle, sonra geç; ekrandaki hata mesajı okunur olsun.
- 3:09–3:16 arası en sıkışık adımdır. Yetişmezse [M]'deki bakım reddini atla, yalnızca anahtarı göster; o cümleyi "Bakımdaki bir araç hiç rezerve edilemiyor" diye tamamla.
- Kapanıştaki mimari cümleleri anlatırken ekran değişmez; doğal konuş, süre payı var.

---

## C. Çekim öncesi kontrol listesi

### Sunucu
- [ ] `appsettings.json` bağlantı dizesi LocalDB'yi gösteriyor (`(localdb)\MSSQLLocalDB`), `UseInMemory` **kapalı** (InMemory modunda `/Database` tablo göstermez).
- [ ] Uygulama F5 ile hatasız açıldı; veritabanı migration ile güncel, açılışta hata yok.
- [ ] Çekimden önce `/Catalog`, `/Rentals`, `/Users`, `/Database` birer kez açıldı, ilk yüklemede takılma yok.
- [ ] Ekran kaydedici hazır (OBS, Xbox Game Bar vb.), **1920×1080**, sistem bildirimleri ve sesler kapalı.
- [ ] Mikrofon testi: 10 sn kayıt al, dinle.

### Demo hesapları
- [ ] Yönetici: `admin` / `admin` — [Y] penceresinde önceden giriş yapılmış, `/Dashboard` açık.
- [ ] Müşteri: çekim sırasında kayıt edilecek (ör. kullanıcı adı `ali`, şifre `12345`, en az 5 karakter). Bu ad zaten varsa `ali2` kullan.
- [ ] [M] penceresi önceden açılmış ve oturumsuz; `/Reservations` yazıldığında giriş ekranına düşmeli.

### Hazır veriler
- [ ] Seed verisi yüklü: 5 marka, 4 kategori, 7 araç, 4 müşteri, 4 kiralama.
- [ ] Seed'deki kiralama tarihleri geçmişte kalmışsa [Y] `/Rentals` → düzenle ile ileri bir tarihe al (vitrindeki rozetler ve çakışma testi buna bağlı).
- [ ] Talep için kullanılacak araç `/Catalog/Details/4`; admin çakışma testinde aynı aracı ve aynı tarihleri seçer.
- [ ] Çan sayacını sıfırla: [Y] çan → **Tümünü okundu say** (artış net görünsün).
- [ ] Bakım testi için ID 4 dışında bir araç seç (müşterinin talep gönderdiği araç bakıma alınmamalı).

### Tarayıcı
- [ ] Yakınlaştırma %100, tam ekran (F11), yer imi çubuğu gizli.
- [ ] İki pencere hazır: **[Y]** normal (admin), **[M]** gizli (müşteri). Geçiş Alt+Tab ile, pencereler tek tek tam ekran.
- [ ] Gereksiz sekmeler ve mesaj bildirimleri kapalı.
- [ ] Fare imleci normal boyutta; tıklamalardan önce kısa bir duraklama.
- [ ] Çekimden önce bir kez sessiz prova: tüm adımları gez, süre tut.

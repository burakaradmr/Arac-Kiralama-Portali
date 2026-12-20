# Araç Kiralama Portalı — Mimari Diyagramlar

> ASP.NET Core MVC (.NET 8) + EF Core + ASP.NET Identity + SignalR

---

## 1. Genel Mimari Akışı

```mermaid
flowchart LR
    T[🌐 Tarayıcı] -->|HTTP| MVC

    subgraph MVC[MVC Katmanı]
        direction TB
        GC[Genel Arayüz<br/>Home / Catalog / Account<br/>AllowAnonymous]
        AC[Admin Paneli<br/>Dashboard / Rentals / Vehicles<br/>Brands / Categories / Users<br/>Authorize Roles=Admin]
        RC[Müşteri Paneli<br/>Reservations<br/>Authorize]
    end

    MVC --> BS[BookingService]
    MVC --> NP[NotificationPublisher]
    MVC --> DIS[DatabaseInfoService]

    BS --> RR[RentalRepository]
    BS --> VR[VehicleRepository]
    NP --> Feed[NotificationFeed]
    NP -->|IHubContext| NH[NotificationHub<br/>AdminGroup<br/>Authorize Roles=Admin]

    MVC --> GR[GenericRepository T]
    GR --> CuR[CustomerRepository]
    GR --> BR[BrandRepository]
    GR --> CR[CategoryRepository]
    RR --> GR
    VR --> GR
    GR --> DbCtx[AppDbContext<br/>IdentityDbContext]

    DbCtx --> ID[(ASP.NET Identity<br/>AspNetUsers / AspNetRoles / …)]
    DbCtx --> DB[(SQL Server<br/>Brands / Categories / Vehicles<br/>Customers / Rentals)]

    NH -.->|SignalR /notificationHub| T
```

> Tarayıcı istekleri **MVC Controller** katmanına ulaşır. Genel arayüz (`AllowAnonymous`), admin paneli (`Authorize Roles=Admin`) ve müşteri paneli (`Authorize`) ayrımlıdır. Controller'lar **BookingService** (müsaitlik), **NotificationPublisher** (SignalR) ve **DatabaseInfoService** (DB gezgini) servislerini kullanır. Tüm veri erişimi **GenericRepository\<T\>** ile **AppDbContext** üzerinden SQL Server'a gider.

---

## 2. Veritabanı Varlık-İlişki Diyagramı (ERD)

```mermaid
erDiagram
    Brands {
        int Id PK
        string Name "benzersiz"
        string Country "null"
    }
    Categories {
        int Id PK
        string Name "benzersiz"
        string Description "null"
    }
    Vehicles {
        int Id PK
        string Plate "benzersiz"
        string Model
        int Year
        decimal DailyPrice
        int Status "Available/Rented/Maintenance"
        string ImageUrl "null"
        int BrandId FK
        int CategoryId FK
    }
    Customers {
        int Id PK
        string FullName
        string Email
        string Phone
        string LicenseNo "null"
        int AppUserId FK "null → AspNetUsers"
    }
    Rentals {
        int Id PK
        int VehicleId FK
        int CustomerId FK
        datetime StartDate
        datetime EndDate
        decimal TotalPrice
        int Status "Reserved/Active/Completed/Cancelled"
        string Notes "null"
    }
    AspNetUsers {
        int Id PK
        string FullName
        bool IsActive
    }
    AspNetRoles { int Id PK }
    AspNetUserRoles { int UserId PK_FK int RoleId PK_FK }

    Brands ||--o{ Vehicles : "1 → N"
    Categories ||--o{ Vehicles : "1 → N"
    Vehicles ||--o{ Rentals : "1 → N"
    Customers ||--o{ Rentals : "1 → N"
    AspNetUsers ||--o| Customers : "1 → 0..1"
    AspNetUsers ||--o{ AspNetUserRoles : ""
    AspNetRoles ||--o{ AspNetUserRoles : ""
```

> **Brands**, **Categories**, **Vehicles**, **Customers**, **Rentals** iş tabloları; **AspNetUsers**, **AspNetRoles**, **AspNetUserRoles** Identity tarafından yönetilir. Her `AppUser` en fazla bir `Customer`'a bağlanır (`AppUserId` nullable). Tüm FK'lerde `DeleteBehavior.Restrict` kullanılır.

---

## 3. Müşteri Kiralama Talebi Akışı

```mermaid
sequenceDiagram
    actor M as Müşteri
    participant D as Catalog/Details
    participant CC as CatalogController
    participant BS as BookingService
    participant RR as RentalRepository
    participant RC as ReservationsController
    participant CuR as CustomerRepository
    participant NP as NotificationPublisher
    participant NH as NotificationHub

    M->>D: Tarih seçer, "Müsaitlik Kontrol Et"
    D->>CC: AJAX GET /Catalog/CheckAvailability
    CC->>BS: CheckAsync(vehicleId, start, end)
    BS->>RR: IsVehicleAvailableAsync(…)

    alt Araç dolu / bakımda
        RR-->>BS: false
        BS-->>CC: BookingCheck(Ok=false, "dolu")
        CC-->>D: JSON { available: false }
        D->>M: ❌ "Bu tarih aralığında dolu."
    else Müsait
        RR-->>BS: true
        BS-->>CC: BookingCheck(Ok=true, Days, TotalPrice)
        CC-->>D: JSON { available: true, days, totalPrice }
        D->>M: ✅ "Müsait. 3 gün · ₺1.500,00"
        M->>D: "Kirala" → POST /Reservations/Create
        D->>RC: POST (VehicleId, StartDate, EndDate)
        RC->>BS: CheckAsync(…) [sunucu tekrar]
        BS-->>RC: Ok=true
        RC->>CuR: Where(AppUserId == user.Id)
        alt İlk talep
            RC->>CuR: AddAsync(new Customer)
        else Sonraki talep
            RC->>CuR: UpdateAsync(customer)
        end
        RC->>RR: AddAsync(Rental Status=Reserved)
        RC->>NP: PublishAsync("Yeni kiralama talebi", …)
        NP->>NH: SendAsync("notification")
        NH-->>D: 🔔 Admin paneline canlı bildirim
        RC-->>D: Redirect /Reservations/Index
        D->>M: 🎉 "Kiralama talebiniz alındı."
    end
```

> Müşteri **Catalog/Details** sayfasında AJAX ile `CheckAvailability` kontrolü yapar. Müsaitse `POST /Reservations/Create` ile talebi gönderir. Sunucu `BookingService` ile tekrar doğrular; kullanıcıya bağlı `Customer` ilk talepte oluşturulur, `Rental` `Reserved` durumunda eklenir, admin paneline SignalR üzerinden canlı bildirim gider.

---

## 4. Durum Geçişleri

```mermaid
stateDiagram-v2
    state "Rental Status" as RS {
        [*] --> Reserved: Create (müşteri / admin)
        Reserved --> Active: Admin başlatır
        Reserved --> Cancelled: Cancel (müşteri / admin)
        Active --> Completed: Admin tamamlar
        Active --> Cancelled: Admin Cancel
        Completed --> [*]
        Cancelled --> [*]
    }

    state "Vehicle Status" as VS {
        [*] --> Available: İlk kayıt
        Available --> Rented: Kiralama Active → SyncVehicleStatusAsync
        Available --> Maintenance: Admin manuel
        Rented --> Available: Tüm kiralamalar bitti → SyncVehicleStatusAsync
        Rented --> Maintenance: Admin manuel
        Maintenance --> Available: Admin manuel
    }

    note right of RS: RentalStatus: Reserved=0 Active=1 Completed=2 Cancelled=3
    note right of VS: VehicleStatus: Available=0 Rented=1 Maintenance=2
```

> **Rental**: `Reserved → Active → Completed` normal akış; `Cancelled` iki ön durumdan da erişilebilir. **Vehicle**: `Available ↔ Rented` geçişleri `SyncVehicleStatusAsync` ile otomatik yönetilir. `Maintenance` durumu yalnızca admin tarafından manuel değiştirilir; bakımdaki araç `BookingService` tarafından reddedilir.

---

## 5. Kayıt → Rol Atama → Bildirim

```mermaid
sequenceDiagram
    actor Z as Ziyaretçi
    participant AcC as AccountController
    participant UM as UserManager
    participant NP as NotificationPublisher
    participant NH as NotificationHub

    Z->>AcC: POST /Account/Register (Username, FullName, Password)
    AcC->>UM: CreateAsync(new AppUser { … })
    UM-->>AcC: Success
    AcC->>UM: AddToRoleAsync(user, "User")
    AcC->>NP: PublishAsync("Yeni üye", "… kayıt oldu.", "/Users", "user")
    NP->>NH: SendAsync("notification", item)
    NH-->>AcC: 🔔 Admin paneline canlı bildirim
    AcC->>UM: SignInAsync(user)
    AcC-->>Z: Redirect /Home/Index
```

> Ziyaretçi `/Account/Register` ile kayıt olur; `AppUser` oluşturulur, `User` rolü atanır, otomatik giriş yapılır ve **NotificationHub** üzerinden yöneticilere canlı bildirim gönderilir (`NotificationItem` ile `AdminGroup` grubuna yayın).
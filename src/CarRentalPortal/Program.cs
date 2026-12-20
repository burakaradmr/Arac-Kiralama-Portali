using CarRentalPortal.Data;
using CarRentalPortal.Hubs;
using CarRentalPortal.Models;
using CarRentalPortal.Repositories;
using CarRentalPortal.Services;
using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var useInMemory = builder.Configuration.GetValue<bool>("UseInMemory");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (useInMemory)
        options.UseInMemoryDatabase("CarRentalPortalTest");
    else
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddScoped(typeof(GenericRepository<>));
builder.Services.AddScoped<VehicleRepository>();
builder.Services.AddScoped<RentalRepository>();
builder.Services.AddScoped<BrandRepository>();
builder.Services.AddScoped<CategoryRepository>();
builder.Services.AddScoped<CustomerRepository>();
builder.Services.AddScoped<DatabaseInfoService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddSingleton<NotificationFeed>();
builder.Services.AddScoped<NotificationPublisher>();

// ASP.NET Identity: üyelik + rol yönetimi (Admin / User roller)
builder.Services.AddIdentity<AppUser, IdentityRole<int>>(options =>
    {
        // Demo kuralı: admin/admin girişi çalışsın; şifre kuralları gevşek tutulur
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 10;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Password.RequiredLength = 5;
        options.Password.RequireDigit = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// Rol / hesap durumu değişikliği açık oturumlara en geç 1 dakikada yansısın
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.Name = "CarRentalPortal.Auth";
    // Tünel/proxy arkasında HTTPS algılanınca çerez Secure olarak işaretlenir
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// Cloudflare Tunnel / ters proxy arkasında gerçek istemci IP'si ve şeması
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Giriş denemelerine IP başına hız sınırı: 1 dakikada 5 deneme
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "bilinmeyen",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

// DataProtection anahtarları: container/Coolify gibi kalıcı olmayan ortamlarda diskte tutulur
// (ortam değişkeni DataProtection__KeysPath). Anahtarlar kaybolursa oturum çerezleri ve
// antiforgery token'ları her restart'ta geçersiz olur.
builder.Services.AddDataProtection().SetApplicationName("CarRentalPortal");
var dataProtectionKeys = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeys))
{
    Directory.CreateDirectory(dataProtectionKeys);
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeys));
}

builder.Services.AddControllersWithViews();
// SignalR: yönetici paneline canlı bildirim (yeni üye / kiralama talebi / araç durumu)
builder.Services.AddSignalR();
// AutoMapper — hocanın kaydıyla aynı: AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly())
builder.Services.AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly());

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
{
    // HTTPS sertleştirmesi; tünel/proxy X-Forwarded-Proto=https gönderdiğinde HTTP istekler yükseltilir.
    app.UseHttpsRedirection();
}

// Türkçe kültür: ₺ para simgesi ve tr-TR sayı/tarih biçimi
var culture = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = new[] { culture },
    SupportedUICultures = new[] { culture }
});

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<NotificationHub>("/notificationHub");

// Veritabanini hazirla (migration + seed)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        if (useInMemory)
        {
            // InMemory'de migration yok; sema dogrudan olusturulur.
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            // SQL Server'da tek yol: migration (EnsureCreated migration gecmisini bozar).
            await db.Database.MigrateAsync();
        }
        await DataSeeder.SeedAsync(db, userManager, roleManager, builder.Configuration, logger);
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex, "Veritabani hazirligi basarisiz. SQL Server calisiyor mu? " +
                              "appsettings.json -> ConnectionStrings:DefaultConnection degerini kontrol edin.");
        // Sessizce devam etmek yerine acikca dur: aksi halde panel 500 verir ve nedeni gorunmez.
        throw;
    }
}

app.Run();

public partial class Program { }

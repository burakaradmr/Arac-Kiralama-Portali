<#
.SYNOPSIS
    Araç Kiralama Portalı — gerçek SQL Server doğrulama betiği (Windows / Visual Studio 2022).
.DESCRIPTION
    1) .NET ve EF araçlarını kontrol eder
    2) Release derleme yapar
    3) Migration'ı gerçek SQL Server / LocalDB'ye uygular
    4) Tablo, FK ve CHECK kısıtlarını sorgular
    5) Uygulamayı başlatıp giriş sayfasının açıldığını doğrular
.EXAMPLE
    .\scripts\verify-sqlserver.ps1
    .\scripts\verify-sqlserver.ps1 -ConnectionString "Server=localhost\SQLEXPRESS;Database=CarRentalPortalDb;Trusted_Connection=True;TrustServerCertificate=True"
#>
param(
    [string]$ConnectionString = "Server=(localdb)\MSSQLLocalDB;Database=CarRentalPortalDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src/CarRentalPortal/CarRentalPortal.csproj"

function Step($text) { Write-Host "`n== $text ==" -ForegroundColor Cyan }

Step "1/6 .NET SDK"
dotnet --version
if ($LASTEXITCODE -ne 0) { throw "dotnet bulunamadi. .NET 8 SDK kurun." }

Step "2/6 EF Core araclari"
$ef = Get-Command dotnet-ef -ErrorAction SilentlyContinue
if (-not $ef) {
    Write-Host "dotnet-ef bulunamadi, kuruluyor..." -ForegroundColor Yellow
    dotnet tool install --global dotnet-ef --version 8.0.11
    $env:PATH = "$env:PATH;$env:USERPROFILE\.dotnet\tools"
}
dotnet ef --version

Step "3/6 Release derleme"
if (-not $SkipBuild) {
    dotnet build $project -c Release
    if ($LASTEXITCODE -ne 0) { throw "Derleme basarisiz." }
}

Step "4/6 Migration uygulama (gercek SQL Server / LocalDB)"
dotnet ef database update --project $project --connection $ConnectionString
if ($LASTEXITCODE -ne 0) { throw "Migration uygulanamadi. SQL Server calisiyor mu? Baglanti dizesini kontrol edin." }

Step "5/6 Sema dogrulama"
$sqlcmd = Get-Command sqlcmd -ErrorAction SilentlyContinue
if ($sqlcmd) {
    $server = ($ConnectionString -split ';' | Where-Object { $_ -match '^(Server|Data Source)=' }) -replace '^(Server|Data Source)=', ''
    $db = "CarRentalPortalDb"
    sqlcmd -S $server -d $db -C -Q @"
SELECT 'Tablo sayisi: ' + CAST(COUNT(*) AS varchar) FROM sys.tables;
SELECT 'FK sayisi: ' + CAST(COUNT(*) AS varchar) FROM sys.foreign_keys;
SELECT 'CHECK sayisi: ' + CAST(COUNT(*) AS varchar) FROM sys.check_constraints;
SELECT 'Migration: ' + STRING_AGG(MigrationId, ', ') FROM __EFMigrationsHistory;
SELECT 'Admin rolunde: ' + CAST(COUNT(*) AS varchar) FROM AspNetUserRoles ur JOIN AspNetRoles r ON r.Id = ur.RoleId WHERE r.Name = 'Admin';
"@
} else {
    Write-Host "sqlcmd bulunamadi — SSMS ile su sorgulari calistirin:" -ForegroundColor Yellow
    Write-Host "  SELECT name FROM sys.tables;"
    Write-Host "  SELECT * FROM __EFMigrationsHistory;"
    Write-Host "  SELECT name FROM sys.check_constraints;"
}

Step "6/6 Uygulamayi baslat ve giris sayfasini dogrula"
if (-not $env:Seed__AdminPassword) {
    # Sabit sifre yazmayin: her calistirmada rastgele uretilir; seeder bu degeri Seed:AdminPassword'tan okur
    $chars = (48..57) + (65..90) + (97..122)
    $env:Seed__AdminPassword = (-join ($chars | Get-Random -Count 14 | ForEach-Object { [char]$_ })) + "!aZ9"
}
Write-Host "Yonetici sifresi (bu oturum icin, not alin): $env:Seed__AdminPassword" -ForegroundColor Green

$job = Start-Job -ScriptBlock {
    param($p, $conn)
    $env:ConnectionStrings__DefaultConnection = $conn
    $env:ASPNETCORE_URLS = "http://127.0.0.1:5082"
    Set-Location (Split-Path $p)
    dotnet run --project $p --no-launch-profile
} -ArgumentList $project, $ConnectionString

Start-Sleep -Seconds 12
try {
    $resp = Invoke-WebRequest -Uri "http://127.0.0.1:5082/Account/Login" -UseBasicParsing -TimeoutSec 10
    Write-Host "Giris sayfasi HTTP: $($resp.StatusCode) · form var mi: $($resp.Content -match 'name=\"Username\"')" -ForegroundColor Green
    $protected = Invoke-WebRequest -Uri "http://127.0.0.1:5082/Vehicles" -UseBasicParsing -MaximumRedirection 0 -ErrorAction SilentlyContinue
    Write-Host "Korumali sayfa (oturumsuz) yonlendirme: $($protected.StatusCode)" -ForegroundColor Green
} catch {
    Write-Host "Uygulama yanit vermedi: $($_.Exception.Message)" -ForegroundColor Red
} finally {
    Stop-Job $job -ErrorAction SilentlyContinue
    Remove-Job $job -Force -ErrorAction SilentlyContinue
}

Write-Host "`nBitti. Ayrintili CRUD/AJAX test adimlari: docs/SQLSERVER-TEST-PLANI.md" -ForegroundColor Cyan

# E-Commerce Microservices - Başlangıç Scripti

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "E-Commerce Microservices Başlatılıyor..." -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# PostgreSQL veritabanlarını oluştur
Write-Host "1. PostgreSQL veritabanları oluşturuluyor..." -ForegroundColor Yellow

$databases = @(
    "identity_db",
    "catalog_db",
    "cart_db",
    "order_db",
    "inventory_db",
    "payment_db",
    "notification_db"
)

function Resolve-PsqlPath {
    # 1) PATH'ten bul
    $cmd = Get-Command psql -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    # 2) Yaygın Windows kurulum yollarını dene
    $candidates = @(
        "$env:ProgramFiles\PostgreSQL\*\bin\psql.exe",
        "$env:ProgramFiles(x86)\PostgreSQL\*\bin\psql.exe",
        "$env:ProgramW6432\PostgreSQL\*\bin\psql.exe"
    )

    foreach ($pattern in $candidates) {
        $found = Get-ChildItem -Path $pattern -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($found) { return $found.FullName }
    }

    return $null
}

$psqlPath = Resolve-PsqlPath

if (-not $psqlPath) {
    Write-Host "   [UYARI] psql bulunamadı (PATH'te değil). DB oluşturma adımı atlandı." -ForegroundColor DarkYellow
    Write-Host "          PostgreSQL client tools kurulu olmalı ve psql erişilebilir olmalı." -ForegroundColor DarkYellow
    Write-Host "          (Örn: PostgreSQL bin klasörünü PATH'e ekleyin.)" -ForegroundColor DarkYellow
} else {
    Write-Host "   psql bulundu: $psqlPath" -ForegroundColor Gray

    foreach ($db in $databases) {
        Write-Host "   - $db kontrol ediliyor..." -ForegroundColor Gray

        # DB var mı? (idempotent)
        # Not: Şifreyi script set ETMİYOR. Kullanıcı:
        # - PGUSER/PGPASSWORD env ile
        # - ya da .pgpass ile
        # - ya da interactive auth (gerekirse)
        # ayarlamalı. Script takılmasın diye -w kullanıyoruz.
        $checkArgs = @(
            "-U", "postgres",
            "-h", "localhost",
            "-d", "postgres",
            "-tAc", "SELECT 1 FROM pg_database WHERE datname='$db';",
            "-w"
        )

        $exists = & $psqlPath @checkArgs 2>$null

        if ($LASTEXITCODE -ne 0) {
            Write-Host "     [UYARI] PostgreSQL'e bağlanılamadı veya yetki yok. DB create adımı atlandı." -ForegroundColor DarkYellow
            Write-Host "            (postgres@localhost erişimi / şifre / servis çalışıyor mu kontrol et.)" -ForegroundColor DarkYellow
            break
        }

        if ($exists -match "1") {
            Write-Host "     ✓ Zaten var: $db" -ForegroundColor DarkGreen
        } else {
            Write-Host "     + Oluşturuluyor: $db" -ForegroundColor Gray
            $createArgs = @(
                "-U", "postgres",
                "-h", "localhost",
                "-d", "postgres",
                "-c", "CREATE DATABASE $db;",
                "-w"
            )

            & $psqlPath @createArgs 2>$null

            if ($LASTEXITCODE -ne 0) {
                Write-Host "     [HATA] $db oluşturulamadı. Yetki/bağlantı/isim çakışması kontrol et." -ForegroundColor Red
            } else {
                Write-Host "     ✓ Oluşturuldu: $db" -ForegroundColor DarkGreen
            }
        }
    }
}

Write-Host ""
Write-Host "2. EF Core migration'lar çalıştırılıyor..." -ForegroundColor Yellow

$services = @(
    "src\services\IdentityService",
    "src\services\CatalogService",
    "src\services\CartService",
    "src\services\OrderService",
    "src\services\InventoryService",
    "src\services\PaymentService",
    "src\services\NotificationService"
)

foreach ($service in $services) {
    $serviceName = Split-Path $service -Leaf
    Write-Host "   - $serviceName migration..." -ForegroundColor Gray

    Push-Location $service
    dotnet ef database update
    $efExit = $LASTEXITCODE
    Pop-Location

    if ($efExit -ne 0) {
        Write-Host "     [HATA] $serviceName migration başarısız (dotnet ef database update)." -ForegroundColor Red
        Write-Host "            Yukarıdaki çıktıyı kontrol et (connection string / DB erişimi / ef tool)." -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "3. Mikroservisler başlatılıyor..." -ForegroundColor Yellow
Write-Host "   Her servis ayrı bir terminalde açılacak..." -ForegroundColor Gray
Write-Host ""

# Gateway başlat
# NOT: placeholder kalsın istedin, bu yüzden yolu sabitlemiyorum.
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$PWD\src\gateway\OcelotGateway'; Write-Host 'API Gateway (Port 5000)' -ForegroundColor Cyan; dotnet run"

Start-Sleep -Seconds 2

# Servisleri başlat
$serviceConfigs = @(
    @{Path="src\services\IdentityService"; Name="Identity Service"; Port="5101"},
    @{Path="src\services\CatalogService"; Name="Catalog Service"; Port="5102"},
    @{Path="src\services\CartService"; Name="Cart Service"; Port="5103"},
    @{Path="src\services\OrderService"; Name="Order Service"; Port="5104"},
    @{Path="src\services\InventoryService"; Name="Inventory Service"; Port="5105"},
    @{Path="src\services\PaymentService"; Name="Payment Service"; Port="5106"},
    @{Path="src\services\NotificationService"; Name="Notification Service"; Port="5107"}
)

foreach ($config in $serviceConfigs) {
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$PWD\$($config.Path)'; Write-Host '$($config.Name) (Port $($config.Port))' -ForegroundColor Green; dotnet run"
    Start-Sleep -Seconds 1
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Tüm servisler başlatıldı!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Erişim URL'leri:" -ForegroundColor Yellow
Write-Host "  • Gateway:      http://localhost:5000" -ForegroundColor White
Write-Host "  • Identity:     http://localhost:5101/swagger" -ForegroundColor White
Write-Host "  • Catalog:      http://localhost:5102/swagger" -ForegroundColor White
Write-Host "  • Cart:         http://localhost:5103/swagger" -ForegroundColor White
Write-Host "  • Order:        http://localhost:5104/swagger" -ForegroundColor White
Write-Host "  • Inventory:    http://localhost:5105/swagger" -ForegroundColor White
Write-Host "  • Payment:      http://localhost:5106/swagger" -ForegroundColor White
Write-Host "  • Notification: http://localhost:5107/swagger" -ForegroundColor White
Write-Host ""
Write-Host "Frontend:" -ForegroundColor Yellow
Write-Host "  • frontend/index.html dosyasını Live Server ile açın" -ForegroundColor White
Write-Host ""
Write-Host "Servisleri durdurmak için tüm PowerShell pencerelerini kapatın." -ForegroundColor Gray
Write-Host ""

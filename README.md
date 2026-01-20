# E-Commerce Microservices
## ASP.NET Core 9 Mikroservis Mimarisi Projesi

Bu proje, mikroservis mimarisi prensiplerine dayalı, tam özellikli bir e-ticaret sistemini içermektedir.

## 🏗️ Mimari

### Servisler
- **Identity Service** (5101): Kullanıcı kaydı ve JWT kimlik doğrulama
- **Catalog Service** (5102): Ürün kataloğu yönetimi
- **Cart Service** (5103): Alışveriş sepeti (PostgreSQL ile session yönetimi)
- **Order Service** (5104): Sipariş oluşturma ve yönetimi
- **Inventory Service** (5105): Stok yönetimi ve rezervasyon
- **Payment Service** (5106): Ödeme işlemleri simülasyonu
- **Notification Service** (5107): Event tabanlı bildirim sistemi

### Gateway
- **Ocelot API Gateway** (5000): Tüm servislere merkezi erişim noktası

### Altyapı
- **PostgreSQL**: Her servis için ayrı database (database-per-service pattern)
- **RabbitMQ**: Event-driven asenkron iletişim
- **EF Core 9**: ORM ve migration yönetimi

## 📋 Önkoşullar

1. **.NET 9 SDK** kurulu olmalı
2. **PostgreSQL** kurulu ve çalışır durumda olmalı
3. **RabbitMQ** kurulu ve çalışır durumda olmalı

### 1) .NET
- **.NET SDK 9.x**

Kontrol:
```powershell
dotnet --version
```

### 2) PostgreSQL Kurulum
- PostgreSQL Server çalışıyor olmalı (varsayılan port: **5432**)
- (Önerilen) **psql** client yüklü olmalı ve mümkünse PATH'te olmalı

Kontrol:
```powershell
psql --version
```

> `psql` PATH'te yoksa `run-all.ps1` DB create adımını atlayacak şekilde tasarlanmıştır; migration adımı yine çalışır.

### 3) RabbitMQ Kurulum
```bash
# Erlang ve RabbitMQ'yu kur
# Management plugin aktif olmalı
# http://localhost:15672 (guest/guest)
```

## 🔐 pgpass.conf (Windows) – psql şifre sormasın

`run-all.ps1` içinde psql ile DB kontrol/oluşturma yapılırken şifre sormaması için önerilir.

1) Klasörü aç:
- `Win + R` → `%APPDATA%\postgresql`
- Yoksa oluştur.

2) `pgpass.conf` oluştur ve içine ekle:
```
localhost:5432:*:postgres:YOUR_PASSWORD
127.0.0.1:5432:*:postgres:YOUR_PASSWORD
```

3) Test:
```powershell
psql -U postgres -h localhost -d postgres -c "SELECT 1;"
```

## 🚀 Kurulum ve Çalıştırma

### Otomatik Başlatma (Önerilen)
Admin modundaki PowerShell’de:
```powershell
# Script çalıştırma engelliyse sadece bu oturum için bypass
Set-ExecutionPolicy -Scope Process Bypass -Force

.\run-all.ps1
```

Bu script:
1) (Varsa) psql ile DB'leri **idempotent** şekilde kontrol eder/oluşturur
2) Tüm servislerde `dotnet ef database update` çalıştırır (DB up-to-date ise bir şey yapmaz)
3) Gateway + tüm servisleri ayrı terminal pencerelerinde başlatır

### Manuel Başlatma

1. **Veritabanlarını Oluştur**
```sql
CREATE DATABASE identity_db;
CREATE DATABASE catalog_db;
CREATE DATABASE cart_db;
CREATE DATABASE order_db;
CREATE DATABASE inventory_db;
CREATE DATABASE payment_db;
CREATE DATABASE notification_db;
```

2. **Migration'ları Çalıştır**
```bash
cd src/services/IdentityService
dotnet ef database update

cd ../CatalogService
dotnet ef database update

# Diğer servisler için tekrarla...
```

3. **Servisleri Başlat** (Her biri ayrı terminal)
```bash
# Terminal 1 - Gateway
cd src/gateway/OcelotGateway
dotnet run

# Terminal 2 - Identity
cd src/services/IdentityService
dotnet run

# Terminal 3 - Catalog
cd src/services/CatalogService
dotnet run

# Diğer servisler için devam et...
```


## 🌐 Frontend

**Seçenek A (önerilen): VS Code Live Server**
1. `frontend/index.html` aç
2. Sağ alttan **Go Live**

**Seçenek B: Python http.server**
```powershell
cd .\frontend
python -m http.server 5500
```
Sonra:
- `http://localhost:5500/index.html`

## 🌐 Hızlı sağlık kontrolü

Gateway üzerinden:
- `http://localhost:5000/health/identity`
- `http://localhost:5000/health/catalog`
- `http://localhost:5000/health/cart`
- `http://localhost:5000/health/order`
- `http://localhost:5000/health/inventory`
- `http://localhost:5000/health/payment`
- `http://localhost:5000/health/notification`

Swagger (doğrudan servisler):
- `http://localhost:5101/swagger` (Identity)
- `http://localhost:5102/swagger` (Catalog)
- `http://localhost:5103/swagger` (Cart)
- `http://localhost:5104/swagger` (Order)
- `http://localhost:5105/swagger` (Inventory)
- `http://localhost:5106/swagger` (Payment)
- `http://localhost:5107/swagger` (Notification)

---

## 📌 Gateway üzerinden kullanılan ana endpoint’ler

Gateway base: `http://localhost:5000`

- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET  /api/products`
- `GET  /api/cart/{userId}`
- `POST /api/cart/{userId}/items`
- `DELETE /api/cart/{userId}`
- `POST /api/orders`
- `GET  /api/orders/user/{userId}`

---

## 🔄 Event akışı (Checkout)

1. **Order oluşturma (sync)**
   - Frontend → Gateway → Order Service: `POST /api/orders`
   - Order Service → RabbitMQ: `OrderCreatedEvent` publish

2. **Stok rezervasyonu (async)**
   - Inventory Service: `OrderCreatedEvent` consume
   - Inventory Service → RabbitMQ: `InventoryReservedEvent` (veya fail) publish

3. **Ödeme (async)**
   - Payment Service: `InventoryReservedEvent` consume
   - Payment Service → RabbitMQ: `PaymentSucceededEvent` (veya fail) publish

4. **Order güncelleme (async)**
   - Order Service: `PaymentSucceededEvent` consume
   - Order status: `Paid` (veya fail)

5. **Bildirim (async)**
   - Notification Service ilgili event'leri consume ederek DB'ye log yazar.

---

## 🛠️ Geliştirme

### Yeni Servis Eklemek

1. Yeni WebAPI projesi oluştur
2. `appsettings.json`'da connection string ekle
3. `ocelot.json`'da route tanımla
4. Solution'a ekle

### Migration Ekleme
```bash
cd src/services/YourService
dotnet ef migrations add MigrationName
dotnet ef database update
```

## 📦 NuGet Paketleri

Ana paketler:
- `Microsoft.EntityFrameworkCore.Design` (9.0.0)
- `Npgsql.EntityFrameworkCore.PostgreSQL` (9.0.0)
- `RabbitMQ.Client` (6.8.1)
- `Ocelot` (23.4.0)

## 🎯 Proje Özellikleri

- ✅ Mikroservis mimarisi
- ✅ Database per service pattern
- ✅ Event-driven architecture (RabbitMQ)
- ✅ API Gateway pattern (Ocelot)
- ✅ JWT Authentication
- ✅ CQRS light (Events)
- ✅ Health checks
- ✅ Background services (Cart cleanup)
- ✅ Asenkron iletişim
- ✅ Senkron iletişim (REST)

## 📝 Notlar

- Her servis bağımsız çalışabilir
- RabbitMQ event'leri asenkron işlenir
- PostgreSQL her servis için ayrı database kullanır
- Basit frontend ile canlı demo
- Payment servisi simülasyon yapar

## 🔧 Sorun Giderme

### PostgreSQL bağlantı hatası
- `appsettings.json` connection string'i kontrol et
- PostgreSQL servisinin çalıştığını doğrula

### RabbitMQ bağlantı hatası
- RabbitMQ servisinin çalıştığını kontrol et
- Management UI'dan queue'ları kontrol et

### “psql is not recognized”
- PostgreSQL client tools kurulu değil ya da PATH’e ekli değil.
- Alternatif: `psql.exe` tam yolu ile çalıştırın veya PATH’e `...\PostgreSQL\<version>\bin` ekleyin.

### Script çalıştırma engeli
```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
.\run-all.ps1
```

### Port çakışması
```powershell
netstat -ano | findstr :5000
taskkill /PID <PID> /F
```

### Migration / DB bağlantı hataları
- PostgreSQL servisinin çalıştığını doğrulayın
- Connection string’lerde host/port/user/pass doğru mu kontrol edin
- `dotnet ef database update` çıktısındaki hatayı takip edin

---

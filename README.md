# Budget Tracker — Kişisel Bütçe ve Harcama Takip Uygulaması

BMB 401 Yazılım Mühendisliği Dönem Projesi (Grup 5) için **N-Katmanlı Mimari** ile geliştirilmiş **ASP.NET Core Web API + ASP.NET Core MVC + SQLite** uygulaması.

## Mimari Katmanlar

1. **`BudgetTracker.Entities`** — Domain Entity sınıfları (`User`, `Transaction`, `BudgetLimit`, `SavingsGoal`, `Badge`), Enum'lar ve tüm DTO sınıfları.
2. **`BudgetTracker.DataAccess`** — EF Core `BudgetTrackerDbContext` (SQLite), Generic Repository ve Unit of Work (`IUnitOfWork`).
3. **`BudgetTracker.Business`** — Servis katmanı (`AuthService`, `TransactionManager`, `LimitManager`, `GoalManager`, `BadgeService`, `ReportService`, `BackupService`), **FluentValidation** kuralları, **AutoMapper** profilleri, SHA-256 hash, JWT üretimi ve kuruş bazlı `MoneyParser`.
4. **`BudgetTracker.WebApi`** — ASP.NET Core Web API (`http://localhost:5050`), JWT Bearer authentication, Global Exception Middleware ve Swagger UI (`/swagger`).
5. **`BudgetTracker.WebUI`** — ASP.NET Core MVC (`http://localhost:5051`), Typed `HttpClient` ile Web API istemcisi, `_Layout` + `_AuthLayout` yapılanması, 6 Partial View, Tasarım Dokümanı renk paleti ve `IBM Plex Sans` responsive arayüz.
6. **`BudgetTracker.Tests`** — In-memory SQLite üzerinde çalışan xUnit birim ve iş kuralı testleri.

## Çalıştırma

Tek komutla hem Web API'yi hem MVC WebUI'yi başlatmak için PowerShell'de:

```powershell
.\start-app.ps1
```

Veya iki ayrı terminalde:

```powershell
dotnet run --project BudgetTracker.WebApi
dotnet run --project BudgetTracker.WebUI
```

* **Web UI (MVC):** `http://localhost:5051`
* **Web API Swagger:** `http://localhost:5050/swagger`
* **Testler:** `dotnet test`

# Kontakt Scraper API

Production-grade C# backend service for automated web scraping, built with **ASP.NET Core Minimal API** and **BackgroundService**. Designed with a unified process model, thread-safe database operations, and change-detection optimization.

---

## Tech Stack

* **Framework:** .NET 10 / ASP.NET Core (Minimal API)
* **Automation:** Microsoft Playwright for .NET
* **Database & ORM:** SQLite with Entity Framework Core (EF Core)
* **Architecture:** Unified Process Model (API + Background Worker) via `IServiceScopeFactory`
* **Resilience & Utilities:** Polly (retries)
* **Documentation:** Swagger / OpenAPI with custom Enum mapping
* **Containerization:** Docker & Docker Compose

---

## Architecture & Key Features

1. **Unified Process Model:** Runs an HTTP API for manual control alongside an automated `BackgroundService` executing scheduled jobs every 15 minutes via `PeriodicTimer`.
3. **Thread-Safe Scope Isolation:** Safely resolves scoped services (like `AppDbContext`) inside a singleton background worker using `IServiceScopeFactory`.
4. **Custom Enum Serialization & Swagger UI Integration:** Maps internal categories (e.g., `ProductCategory.Smartphones`) to clean, API-friendly string representations (e.g., `smartphones`) using custom schema mapping.
5. **Robust DTO & Entity Design:** Implements `DistinctBy` filtering and batch processing to ensure high performance and data integrity.

---

## Getting Started (Local Development)

### Prerequisites
* .NET 10 SDK installed
* Docker & Docker Compose (optional, for containerized run)

### Running via Docker Compose (Recommended)
1. Clone the repository:
   ```bash
   git clone https://github.com/SahibQuliyev/KontaktParser.git
   ```
2. Run docker compose
   ```bash
   docker compose up -d
   ```
3. Open Swagger UI in your browser: http://localhost:5000/swagger

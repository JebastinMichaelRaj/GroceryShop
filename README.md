# 🛒 GroceryShop Management System

A **production-ready, enterprise-grade Grocery Shop Management System** built with ASP.NET Core 8, clean architecture, Dapper, and SQL Server stored procedures. Features a full-stack MVC web frontend with light/dark mode, PWA support, and a separate REST API layer.

---

## 📐 Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│                     GroceryShop Solution                        │
│                                                                  │
│  ┌──────────────────┐     ┌──────────────────────────────────┐  │
│  │  GroceryShop.API │     │       GroceryShop.Web            │  │
│  │  (REST API)      │     │  (MVC Frontend / Razor Pages)    │  │
│  │  - Controllers   │     │  - Controllers                   │  │
│  │  - JWT Auth      │     │  - Cookie Auth                   │  │
│  │  - Swagger       │     │  - Bootstrap 5 UI                │  │
│  │  - Middleware    │     │  - Light/Dark Mode               │  │
│  └────────┬─────────┘     └──────────────┬───────────────────┘  │
│           │                              │                       │
│           └──────────────┬───────────────┘                       │
│                          ▼                                       │
│           ┌──────────────────────────┐                           │
│           │   GroceryShop.Application│                           │
│           │   - DTOs                 │                           │
│           │   - Service Interfaces   │                           │
│           │   - Repository Interfaces│                           │
│           │   - FluentValidation     │                           │
│           └──────────────┬───────────┘                           │
│                          ▼                                       │
│           ┌──────────────────────────┐                           │
│           │ GroceryShop.Infrastructure│                          │
│           │   - Dapper Repositories  │                           │
│           │   - Service Impls        │                           │
│           │   - JWT / Email / Excel  │                           │
│           │   - File Storage         │                           │
│           └──────────────┬───────────┘                           │
│                          ▼                                       │
│           ┌──────────────────────────┐                           │
│           │   GroceryShop.Database   │                           │
│           │   - DDL Schema           │                           │
│           │   - Stored Procedures    │                           │
│           │   - Seed Data            │                           │
│           └──────────────────────────┘                           │
│                          ▼                                       │
│                  ┌───────────────┐                               │
│                  │  SQL Server   │                               │
│                  │  GroceryShopDB│                               │
│                  └───────────────┘                               │
└─────────────────────────────────────────────────────────────────┘
```

---

## 🗃️ Database ERD (Mermaid)

```mermaid
erDiagram
    Roles ||--o{ Users : has
    Users ||--o{ RefreshTokens : has
    Users ||--o| StaffProfiles : has
    Users ||--o{ Notifications : receives
    Roles ||--o{ RoleMenuPermissions : has
    Menus ||--o{ RoleMenuPermissions : grants
    Menus ||--o{ Menus : parent

    Categories ||--o{ Products : contains
    Categories ||--o{ Categories : parent
    Units ||--o{ Products : measures
    Products ||--o{ ProductImages : has
    Products ||--o{ OrderItems : appears_in
    Products ||--o{ ProductReviews : receives
    Products ||--o{ StockMovements : tracked_by
    Products ||--o{ PricingRules : has

    Customers ||--o{ Orders : places
    Customers ||--o{ Addresses : has
    Customers ||--o{ ProductReviews : writes
    Addresses ||--o{ Orders : used_in
    Coupons ||--o{ Orders : applied_to
    Coupons ||--o{ CouponUsages : tracks

    Orders ||--o{ OrderItems : contains
    Orders ||--o{ OrderStatusHistory : tracks
    Orders ||--o{ CouponUsages : uses
    StaffProfiles ||--o{ Orders : delivers

    Users ||--o{ AuditLogs : creates
    Users ||--o{ StoreSettings : updates
```

---

## 🏗️ Project Structure

```
GroceryShop/
├── GroceryShop.API/                  # REST API (JWT auth, Swagger)
│   ├── Controllers/Controllers.cs    # All 12 API controllers
│   ├── Middleware/Middleware.cs       # Exception handler, Permission filter, Logging
│   ├── Program.cs                    # API startup
│   └── appsettings.json
│
├── GroceryShop.Application/          # Domain logic (no infrastructure deps)
│   ├── Common/ApiResponse.cs         # Unified API envelope + PagedResult
│   ├── DTOs/AllDTOs.cs              # All request/response models
│   ├── Interfaces/
│   │   ├── IServices.cs             # 14 service interfaces
│   │   ├── IRepositories.cs         # 13 repository interfaces
│   │   └── IExcelService.cs
│   └── Validators/Validators.cs      # FluentValidation for all DTOs
│
├── GroceryShop.Infrastructure/       # Implementations
│   ├── Data/BaseRepository.cs        # Dapper SP-execution helpers
│   ├── Repositories/Repositories.cs  # All 13 Dapper repositories
│   ├── Services/Services.cs          # All 12 application services
│   ├── Services/InfraServices.cs     # JWT, Email, Excel (OpenXML), FileStorage
│   └── InfrastructureRegistration.cs # DI registration
│
├── GroceryShop.Database/
│   ├── Tables/001_Schema.sql         # Full DDL — 22 tables, indexes, FKs
│   ├── StoredProcedures/
│   │   ├── Auth/usp_Auth.sql         # 12 auth SPs
│   │   ├── Products/usp_Products.sql # 14 product SPs
│   │   ├── Orders/usp_Orders.sql     # 10 order SPs
│   │   └── Reports/usp_Reports.sql   # Reports, menus, coupons, feedback SPs
│   └── Seeds/001_SeedData.sql        # Roles, users, products, settings
│
└── GroceryShop.Web/                  # MVC frontend
    ├── Controllers/WebControllers.cs # 8 web controllers
    ├── Views/
    │   ├── Shared/_Layout.cshtml     # Full sidebar layout with dark mode
    │   ├── Auth/Login.cshtml
    │   ├── Dashboard/Index.cshtml    # Stats, charts, heatmap, reorder widget
    │   ├── Products/Index.cshtml     # Product catalog + barcode scanner
    │   ├── Orders/Index.cshtml
    │   ├── Orders/Details.cshtml     # Order lifecycle + status timeline
    │   ├── Reports/Sales.cshtml      # Chart.js revenue charts
    │   ├── Settings/Index.cshtml     # Grouped settings tabs
    │   ├── Users/Index.cshtml        # User management + role matrix
    │   └── Feedback/Index.cshtml     # Review moderation
    ├── wwwroot/
    │   ├── css/site.css              # Full light/dark CSS with CSS variables
    │   ├── js/site.js                # Dark mode, sidebar, notifications, barcode
    │   ├── sw.js                     # PWA service worker
    │   └── manifest.json             # PWA manifest
    └── Program.cs
```

---

## 🚀 Quick Start

### Prerequisites

- .NET 8 SDK
- SQL Server 2019+ (or SQL Server Express / LocalDB for dev)

### 1. Clone and restore

```bash
git clone https://github.com/your-org/groceryshop.git
cd GroceryShop
dotnet restore
```

### 2. Set up the database

Open SQL Server Management Studio (or `sqlcmd`) and run scripts in order:

```sql
-- 1. Create schema
\i GroceryShop.Database/Tables/001_Schema.sql

-- 2. Create stored procedures
\i GroceryShop.Database/StoredProcedures/Auth/usp_Auth.sql
\i GroceryShop.Database/StoredProcedures/Products/usp_Products.sql
\i GroceryShop.Database/StoredProcedures/Orders/usp_Orders.sql
\i GroceryShop.Database/StoredProcedures/Reports/usp_Reports.sql

-- 3. Seed data
\i GroceryShop.Database/Seeds/001_SeedData.sql
```

Or use the batch runner:
```bash
sqlcmd -S localhost -E -i "GroceryShop.Database/Tables/001_Schema.sql"
sqlcmd -S localhost -E -i "GroceryShop.Database/StoredProcedures/Auth/usp_Auth.sql"
# ... etc
```

### 3. Configure connection string

Edit `appsettings.json` in both `GroceryShop.API` and `GroceryShop.Web`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=GroceryShopDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

### 4. Run the API

```bash
cd GroceryShop.API
dotnet run
# → https://localhost:7001/swagger
```

### 5. Run the Web frontend

```bash
cd GroceryShop.Web
dotnet run
# → https://localhost:7000
```

### 6. Default Login Credentials

| Role       | Email                          | Password   |
|------------|--------------------------------|------------|
| SuperAdmin | superadmin@groceryshop.com     | Admin@123  |
| Admin      | admin@groceryshop.com          | Admin@123  |
| Staff      | staff@groceryshop.com          | Admin@123  |
| Customer   | alice@example.com              | Admin@123  |

> ⚠️ **Change all default passwords immediately in production!**

---

## ⚙️ Environment Variables / Configuration

| Key                                | Description                            | Default         |
|------------------------------------|----------------------------------------|-----------------|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string        | *(required)*    |
| `Jwt:Secret`                       | JWT signing secret (min 32 chars)      | *(required)*    |
| `Jwt:Issuer`                       | JWT issuer claim                       | GroceryShopAPI  |
| `Jwt:Audience`                     | JWT audience claim                     | GroceryShopClients |
| `Jwt:ExpiryMinutes`                | Access token lifespan                  | 60              |
| `Smtp:Host`                        | SMTP server hostname                   | smtp.gmail.com  |
| `Smtp:Port`                        | SMTP port                              | 587             |
| `Smtp:Username`                    | SMTP auth username                     | —               |
| `Smtp:Password`                    | SMTP auth password                     | —               |
| `Smtp:FromEmail`                   | Sender email address                   | noreply@...     |
| `FileStorage:Root`                 | Local upload directory                 | wwwroot/uploads |
| `FileStorage:BaseUrl`              | Public URL prefix for uploads          | /uploads        |

---

## 🔌 API Endpoints Summary

| Method   | Endpoint                              | Description                    |
|----------|---------------------------------------|--------------------------------|
| POST     | `/api/auth/login`                     | Authenticate, get JWT          |
| POST     | `/api/auth/refresh`                   | Refresh access token           |
| POST     | `/api/auth/logout`                    | Revoke refresh token           |
| GET      | `/api/products`                       | List products (paged, filtered)|
| GET      | `/api/products/barcode/{barcode}`     | Barcode lookup                 |
| POST     | `/api/products`                       | Create product                 |
| POST     | `/api/products/{id}/stock`            | Adjust stock                   |
| GET      | `/api/products/low-stock`             | Low stock alert list           |
| GET      | `/api/products/reorder-suggestions`   | Smart reorder suggestions      |
| GET      | `/api/orders`                         | List orders                    |
| POST     | `/api/orders`                         | Create order (with coupon)     |
| PUT      | `/api/orders/{id}/status`             | Update order status            |
| GET      | `/api/orders/{id}/invoice`            | Download Excel invoice         |
| POST     | `/api/coupons/validate`               | Validate coupon code           |
| GET      | `/api/dashboard/stats`                | Dashboard KPIs                 |
| GET      | `/api/dashboard/heatmap`              | Activity heatmap data          |
| GET      | `/api/reports/sales`                  | Sales report                   |
| GET      | `/api/reports/sales/export`           | Export sales to Excel          |
| GET      | `/api/reports/inventory`              | Inventory valuation            |
| POST     | `/api/menus/permissions`              | Save role-menu permission      |
| GET      | `/api/notifications`                  | Get user notifications         |
| PUT      | `/api/notifications/read`             | Mark all notifications read    |
| GET      | `/api/audit`                          | Audit trail (SuperAdmin/Admin) |

Full Swagger docs at: `https://localhost:7001/swagger`

---

## ✨ Feature Highlights

### 🔐 Dynamic Permission System
Menus and their CRUD permissions (View/Add/Edit/Delete) are stored in SQL and evaluated at runtime. The sidebar renders only what the logged-in role is permitted to see. No hardcoded `[Authorize(Roles = "...")]` on every action — one `RequireMenuPermission` attribute reads from DB.

### 📊 Activity Heatmap
A GitHub-style contribution heatmap of order activity over the past 365 days, built in vanilla JS with no external library.

### 🤖 Smart Reorder Suggestions
The `usp_GetReorderSuggestions` SP calculates average daily sales velocity over the past 30 days, then suggests reorder quantities for any product where current stock ≤ reorder level, giving **days of stock remaining** prominently.

### 📦 Barcode Scanner Integration
Any `<input data-barcode-input="true">` listens for rapid keystroke sequences (scanner emulation) and fires a `barcodeScanned` custom event. The Products page uses this for instant product lookup at checkout without any additional hardware driver.

### 🌐 PWA Support
A service worker caches static assets for offline use. The app is installable on iOS and Android home screens via `manifest.json`.

### 🌙 Light/Dark Mode
Theme is toggled via a button, stored in `localStorage`, and applied via `data-bs-theme` attribute on `<html>`. All colors use CSS custom properties on `:root`, so the entire UI switches instantly with zero FOUC.

### 📝 Audit Trail
Every significant data mutation calls `usp_WriteAuditLog` which records: table name, record ID, action (INSERT/UPDATE/DELETE), old values (JSON), new values (JSON), who made the change, and when.

### 📧 Email Abstraction
`IEmailService` is fully interface-abstracted. The MailKit SMTP implementation can be swapped for SendGrid, Amazon SES, or any other provider by implementing the interface — no code changes elsewhere.

---

## 🧱 Design Decisions

- **All DB calls via stored procedures** — zero inline SQL or EF Core. This gives DBAs full control over query plans and makes security auditing straightforward.
- **Repository → Service → Controller layers** are strictly enforced. Controllers call services; services call repositories; repositories call SPs via Dapper.
- **`ApiResponse<T>` envelope** — every API response (success or failure) is wrapped uniformly, so frontend code always has a predictable shape.
- **Cancellation tokens** flow through every async method from controller to SP execution.
- **BCrypt cost factor 11** for password hashing — secure against brute force while fast enough for interactive use.

---

## 📋 Stored Procedure Naming Convention

All SPs follow `usp_VerbEntity` pattern:

| Prefix     | Example                    |
|------------|----------------------------|
| `usp_Get`  | `usp_GetProductById`       |
| `usp_Create` | `usp_CreateOrder`        |
| `usp_Update` | `usp_UpdateOrderStatus`  |
| `usp_Delete` | `usp_DeleteCategory`     |
| `usp_Write`  | `usp_WriteAuditLog`      |

---

## 🔄 Order Status Lifecycle

```
Pending → Confirmed → Packed → Dispatched → Delivered
   ↓           ↓          ↓          ↓
Cancelled   Cancelled  Cancelled  (terminal)
```

Stock is deducted when an order is **created**. If an order is **Cancelled**, stock is automatically restored via the `usp_UpdateOrderStatus` SP.

---

## 📦 Tech Stack

| Layer          | Technology                                    |
|----------------|-----------------------------------------------|
| Framework      | ASP.NET Core 8                                |
| ORM            | Dapper (SP-only, no EF Core)                  |
| Database       | SQL Server 2019+                              |
| Auth           | JWT Bearer (API) + Cookie Auth (Web)         |
| Validation     | FluentValidation 11                           |
| Logging        | Serilog (file + console)                      |
| Excel/Import   | DocumentFormat.OpenXml (no third-party PDF)   |
| Email          | MailKit (SMTP)                                |
| UI Framework   | Bootstrap 5.3                                 |
| Charts         | Chart.js 4                                    |
| Tables         | DataTables.js                                 |
| Barcode        | ZXing JS (browser barcode emulation)          |
| PWA            | Custom service worker                         |

---

## 🤝 Contributing

1. Fork the repo
2. Create feature branch: `git checkout -b feature/your-feature`
3. Write your SP and corresponding repository/service
4. Add FluentValidation for new DTOs
5. Submit a PR with a clear description

---

## 📄 License

MIT License — see `LICENSE` file for details.

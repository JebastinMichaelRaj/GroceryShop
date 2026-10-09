# 🔐 Auth Module

## Responsibilities
- JWT access token generation (HS256, configurable expiry)
- Refresh token rotation — old token revoked and replaced on each refresh
- BCrypt password hashing with cost factor 11
- Account lockout after N failed attempts (configurable in settings)
- Login/logout with IP address logging
- Cookie-based auth for the MVC web frontend (separate from JWT)

## Key Stored Procedures
| SP | Purpose |
|----|---------|
| `usp_GetUserByEmail` | Fetch user + role for login |
| `usp_UpdateLoginSuccess` | Reset fail count, set LastLoginAt |
| `usp_UpdateLoginFailed` | Increment fail count, set LockoutEnd after threshold |
| `usp_SaveRefreshToken` | Persist new refresh token |
| `usp_GetRefreshToken` | Validate refresh token |
| `usp_RevokeRefreshToken` | Mark token revoked on logout |

## Extension Points
- Replace BCrypt with Argon2 by modifying `AuthService.LoginAsync`
- Add OAuth/OIDC by implementing a new `IAuthService` provider
- Add 2FA by inserting a TOTP verification step in `LoginAsync`

---

# 📦 Products Module

## Responsibilities
- Full product CRUD with multi-image upload
- SKU and barcode uniqueness enforced at SP level
- Stock movement ledger — every change recorded
- Low-stock and reorder suggestion computation
- Bulk Excel import via OpenXML
- Barcode scanner integration (browser JS)

## Key Stored Procedures
| SP | Purpose |
|----|---------|
| `usp_GetProducts` | Paged, filtered, sorted listing |
| `usp_GetProductByBarcode` | Instant checkout barcode lookup |
| `usp_CreateProduct` | Create + initial stock movement |
| `usp_AdjustStock` | Transactional stock in/out/adjustment |
| `usp_GetLowStockProducts` | Alert list |
| `usp_GetReorderSuggestions` | 30-day sales velocity → reorder qty |

## Extension Points
- Add product variants (size/colour) by creating a `ProductVariants` table
- Plug in cloud storage (S3/Azure Blob) by implementing `IFileStorageService`

---

# 🛒 Orders Module

## Responsibilities
- Full order lifecycle: Pending → Confirmed → Packed → Dispatched → Delivered
- Coupon validation and application at order creation
- Automatic stock deduction on create; restoration on cancellation
- Delivery staff assignment
- Dashboard KPI aggregation
- Activity heatmap (365 days)

## Key Stored Procedures
| SP | Purpose |
|----|---------|
| `usp_CreateOrder` | Transactional: validate stock, apply coupon, insert items, deduct stock |
| `usp_UpdateOrderStatus` | Validate transition, record history, restore stock on cancel |
| `usp_AssignDeliveryStaff` | Assign staff, log in history |
| `usp_GetDashboardStats` | KPIs + recent orders (3 result sets) |
| `usp_GetActivityHeatmap` | 365-day order count by date |

## Extension Points
- Add real-time delivery tracking by adding a `DeliveryTracking` table
- Integrate payment gateway webhook by extending `PaymentStatus` handling

---

# 📊 Reports Module

## Responsibilities
- Sales summary with daily breakdown and top products
- Inventory valuation (cost value, retail value, potential profit)
- Staff delivery performance
- Excel export of all reports via OpenXML

## Key Stored Procedures
| SP | Purpose |
|----|---------|
| `usp_GetSalesReport` | Summary + daily breakdown + top 10 products (3 result sets) |
| `usp_GetInventoryValuationReport` | Per-product cost/retail value |
| `usp_GetStaffPerformanceReport` | Delivery count, avg time, completion rate |

## Extension Points
- Add PDF export by implementing an `IPdfService` (Playwright, PuppeteerSharp, or QuestPDF)
- Add scheduled email reports via a `BackgroundService` + `IEmailService`

---

# 🔔 Notifications & Feedback

## Responsibilities
- In-app notification creation, delivery, and read tracking
- Product review submission (verified purchasers only)
- Admin moderation (approve/hide)

## Key Stored Procedures
| SP | Purpose |
|----|---------|
| `usp_CreateNotification` | Insert notification for a user |
| `usp_GetUserNotifications` | Paged, unread filter |
| `usp_MarkNotificationsRead` | Mark one or all read |
| `usp_CreateReview` | Submit review (validates purchase) |
| `usp_ModerateReview` | Approve or hide |

## Extension Points
- Add push notifications via Web Push API + VAPID keys
- Add email digest of unread notifications via background job

---

# ⚙️ Settings Module

## Responsibilities
- Key-value store for all configurable settings (store name, tax rate, SMTP, etc.)
- Grouped by category for UI tab display
- Settings read by services at runtime (no restart required)

## Key Stored Procedures
| SP | Purpose |
|----|---------|
| `usp_GetSettings` | All settings, optionally filtered by category |
| `usp_UpdateSetting` | Update single setting by key |

## Extension Points
- Add setting encryption for secrets (SMTP password, API keys)
- Add validation per DataType in the UI

---

# 📋 Audit Trail

## Responsibilities
- Immutable append-only log of every CREATE/UPDATE/DELETE
- Records: table, record ID, action, old JSON, new JSON, user, timestamp, IP

## Key Stored Procedures
| SP | Purpose |
|----|---------|
| `usp_WriteAuditLog` | Append audit entry (called from other SPs) |
| `usp_GetAuditLogs` | Paged, filtered query |

## Extension Points
- Ship audit logs to an external SIEM by implementing an `IAuditExporter`
- Add before/after diff highlighting in the UI

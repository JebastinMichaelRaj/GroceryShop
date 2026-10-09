using GroceryShop.Application.Common;
using GroceryShop.Application.DTOs;
using GroceryShop.Application.Interfaces;
using GroceryShop.API.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GroceryShop.API.Controllers;

[ApiController]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    protected int CurrentUserId =>
        int.TryParse(User.FindFirst("sub")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;
    protected string CurrentRole => User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";
    protected string? ClientIP => HttpContext.Connection.RemoteIpAddress?.ToString();
}

// ============================================================
// AuthController
// ============================================================
/// <summary>Handles authentication — login, token refresh, logout, password change.</summary>
[Route("api/auth")]
public class AuthController : BaseApiController
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Authenticate with email and password.</summary>
    /// <response code="200">Returns JWT access token and refresh token.</response>
    /// <response code="401">Invalid credentials or account locked.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), 200)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _auth.LoginAsync(request, ClientIP, ct);
        return StatusCode(result.StatusCode ?? 200, result);
    }

    /// <summary>Refresh access token using a valid refresh token.</summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), 200)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var result = await _auth.RefreshTokenAsync(request, ct);
        return StatusCode(result.StatusCode ?? 200, result);
    }

    /// <summary>Revoke refresh token (logout).</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request, CancellationToken ct)
        => Ok(await _auth.LogoutAsync(request.RefreshToken, ct));

    /// <summary>Change current user's password.</summary>
    [HttpPut("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
        => Ok(await _auth.ChangePasswordAsync(CurrentUserId, request, ct));
}

// ============================================================
// UsersController
// ============================================================
/// <summary>User management — CRUD, avatars.</summary>
[Route("api/users")]
[Authorize]
public class UsersController : BaseApiController
{
    private readonly IUserService _users;
    private readonly IFileStorageService _storage;
    public UsersController(IUserService users, IFileStorageService storage)
    { _users = users; _storage = storage; }

    /// <summary>Get paginated list of users.</summary>
    [HttpGet]
    [RequireMenuPermission("Users", "View")]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? roleId, [FromQuery] bool? isActive, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _users.GetUsersAsync(roleId, isActive, search, page, pageSize, ct));

    /// <summary>Get user by ID.</summary>
    [HttpGet("{id:int}")]
    [RequireMenuPermission("Users", "View")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await _users.GetUserByIdAsync(id, ct));

    /// <summary>Create a new user.</summary>
    [HttpPost]
    [RequireMenuPermission("Users", "Add")]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct)
        => Ok(await _users.CreateUserAsync(request, CurrentUserId, ct));

    /// <summary>Update user details.</summary>
    [HttpPut("{id:int}")]
    [RequireMenuPermission("Users", "Edit")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserRequest request, CancellationToken ct)
        => Ok(await _users.UpdateUserAsync(id, request, CurrentUserId, ct));

    /// <summary>Soft-delete a user.</summary>
    [HttpDelete("{id:int}")]
    [RequireMenuPermission("Users", "Delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => Ok(await _users.DeleteUserAsync(id, CurrentUserId, ct));

    /// <summary>Upload user avatar image.</summary>
    [HttpPost("{id:int}/avatar")]
    [Authorize]
    public async Task<IActionResult> UploadAvatar(int id, IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0) return BadRequest("No file provided.");
        string url = await _storage.UploadAsync(file.OpenReadStream(), file.FileName, "avatars", ct);
        return Ok(await _users.UpdateAvatarAsync(id, url, ct));
    }
}

// ============================================================
// ProductsController
// ============================================================
/// <summary>Product catalog management — CRUD, images, stock, barcode lookup.</summary>
[Route("api/products")]
[Authorize]
public class ProductsController : BaseApiController
{
    private readonly IProductService _products;
    private readonly IFileStorageService _storage;
    public ProductsController(IProductService products, IFileStorageService storage)
    { _products = products; _storage = storage; }

    /// <summary>Get products with optional filters and pagination.</summary>
    [HttpGet]
    [RequireMenuPermission("Products", "View")]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? categoryId, [FromQuery] string? search,
        [FromQuery] bool? isActive, [FromQuery] bool lowStock = false,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string sortBy = "CreatedAt", [FromQuery] bool sortDesc = true,
        CancellationToken ct = default)
        => Ok(await _products.GetProductsAsync(categoryId, search, isActive, lowStock, page, pageSize, sortBy, sortDesc, ct));

    /// <summary>Get product by ID.</summary>
    [HttpGet("{id:int}")]
    [RequireMenuPermission("Products", "View")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await _products.GetProductByIdAsync(id, ct));

    /// <summary>Look up product by barcode — used by barcode scanner at checkout.</summary>
    [HttpGet("barcode/{barcode}")]
    [RequireMenuPermission("Products", "View")]
    public async Task<IActionResult> GetByBarcode(string barcode, CancellationToken ct)
        => Ok(await _products.GetProductByBarcodeAsync(barcode, ct));

    /// <summary>Create a new product.</summary>
    [HttpPost]
    [RequireMenuPermission("Products", "Add")]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken ct)
        => Ok(await _products.CreateProductAsync(request, CurrentUserId, ct));

    /// <summary>Update product details.</summary>
    [HttpPut("{id:int}")]
    [RequireMenuPermission("Products", "Edit")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequest request, CancellationToken ct)
        => Ok(await _products.UpdateProductAsync(id, request, CurrentUserId, ct));

    /// <summary>Adjust product stock (StockIn, StockOut, Adjustment, Return).</summary>
    [HttpPost("{id:int}/stock")]
    [RequireMenuPermission("Products", "Edit")]
    public async Task<IActionResult> AdjustStock(int id, [FromBody] StockAdjustRequest request, CancellationToken ct)
        => Ok(await _products.AdjustStockAsync(id, request, CurrentUserId, ct));

    /// <summary>Upload a product image.</summary>
    [HttpPost("{id:int}/images")]
    [RequireMenuPermission("Products", "Edit")]
    public async Task<IActionResult> UploadImage(int id, IFormFile file, [FromQuery] bool isPrimary = false, CancellationToken ct = default)
    {
        if (file == null || file.Length == 0) return BadRequest("No file provided.");
        string url = await _storage.UploadAsync(file.OpenReadStream(), file.FileName, "products", ct);
        return Ok(await _products.AddProductImageAsync(id, url, isPrimary, 0, ct));
    }

    /// <summary>Delete a product image.</summary>
    [HttpDelete("images/{imageId:int}")]
    [RequireMenuPermission("Products", "Edit")]
    public async Task<IActionResult> DeleteImage(int imageId, CancellationToken ct)
        => Ok(await _products.DeleteProductImageAsync(imageId, ct));

    /// <summary>Get all low-stock products.</summary>
    [HttpGet("low-stock")]
    [RequireMenuPermission("Products", "View")]
    public async Task<IActionResult> LowStock(CancellationToken ct)
        => Ok(await _products.GetLowStockProductsAsync(ct));

    /// <summary>Get smart reorder suggestions based on sales velocity.</summary>
    [HttpGet("reorder-suggestions")]
    [RequireMenuPermission("Products", "View")]
    public async Task<IActionResult> ReorderSuggestions(CancellationToken ct)
        => Ok(await _products.GetReorderSuggestionsAsync(ct));

    /// <summary>Bulk import products via Excel file.</summary>
    [HttpPost("bulk-import")]
    [RequireMenuPermission("Products", "Add")]
    public async Task<IActionResult> BulkImport(IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0) return BadRequest("No file provided.");
        return Ok(await _products.BulkImportProductsAsync(file.OpenReadStream(), CurrentUserId, ct));
    }
}

// ============================================================
// CategoriesController
// ============================================================
/// <summary>Product category management.</summary>
[Route("api/categories")]
[Authorize]
public class CategoriesController : BaseApiController
{
    private readonly ICategoryService _categories;
    private readonly IFileStorageService _storage;
    public CategoriesController(ICategoryService categories, IFileStorageService storage)
    { _categories = categories; _storage = storage; }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(await _categories.GetCategoriesAsync(includeInactive, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await _categories.GetCategoryByIdAsync(id, ct));

    [HttpPost]
    [RequireMenuPermission("Categories", "Add")]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
        => Ok(await _categories.CreateCategoryAsync(request, CurrentUserId, ct));

    [HttpPut("{id:int}")]
    [RequireMenuPermission("Categories", "Edit")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
        => Ok(await _categories.UpdateCategoryAsync(id, request, CurrentUserId, ct));

    [HttpDelete("{id:int}")]
    [RequireMenuPermission("Categories", "Delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => Ok(await _categories.DeleteCategoryAsync(id, CurrentUserId, ct));

    [HttpPost("{id:int}/image")]
    [RequireMenuPermission("Categories", "Edit")]
    public async Task<IActionResult> UploadImage(int id, IFormFile file, CancellationToken ct)
    {
        if (file == null) return BadRequest();
        string url = await _storage.UploadAsync(file.OpenReadStream(), file.FileName, "categories", ct);
        var existing = (await _categories.GetCategoryByIdAsync(id, ct)).Data;
        if (existing == null) return NotFound();
        await _categories.UpdateCategoryAsync(id,
            new UpdateCategoryRequest(existing.ParentId, existing.Name, existing.Description, url, existing.DisplayOrder, existing.IsActive),
            CurrentUserId, ct);
        return Ok(new { imageUrl = url });
    }
}

// ============================================================
// OrdersController
// ============================================================
/// <summary>Order lifecycle management.</summary>
[Route("api/orders")]
[Authorize]
public class OrdersController : BaseApiController
{
    private readonly IOrderService _orders;
    private readonly IReportService _reports;
    private readonly ISettingsService _settings;

    public OrdersController(IOrderService orders, IReportService reports, ISettingsService settings)
    { _orders = orders; _reports = reports; _settings = settings; }

    [HttpGet]
    [RequireMenuPermission("Orders", "View")]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? customerId, [FromQuery] string? status,
        [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate,
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await _orders.GetOrdersAsync(customerId, status, startDate, endDate, search, page, pageSize, ct));

    [HttpGet("{id:int}")]
    [RequireMenuPermission("Orders", "View")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
        => Ok(await _orders.GetOrderByIdAsync(id, ct));

    [HttpPost]
    [RequireMenuPermission("Orders", "Add")]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest request, CancellationToken ct)
        => Ok(await _orders.CreateOrderAsync(request, CurrentUserId, ct));

    [HttpPut("{id:int}/status")]
    [RequireMenuPermission("Orders", "Edit")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest request, CancellationToken ct)
        => Ok(await _orders.UpdateOrderStatusAsync(id, request, CurrentUserId, ct));

    [HttpPost("{id:int}/assign-delivery")]
    [RequireMenuPermission("Orders", "Edit")]
    public async Task<IActionResult> AssignDelivery(int id, [FromBody] AssignDeliveryRequest request, CancellationToken ct)
        => Ok(await _orders.AssignDeliveryStaffAsync(id, request, CurrentUserId, ct));

    /// <summary>Download order invoice as Excel.</summary>
    [HttpGet("{id:int}/invoice")]
    [RequireMenuPermission("Orders", "View")]
    public async Task<IActionResult> DownloadInvoice(int id, CancellationToken ct)
    {
        var orderResult = await _orders.GetOrderByIdAsync(id, ct);
        if (!orderResult.Success || orderResult.Data == null) return NotFound();

        string storeName = await _settings.GetSettingValueAsync<string>("store.name", ct) ?? "GroceryShop";
        string storeAddress = await _settings.GetSettingValueAsync<string>("store.address", ct) ?? "";
        string currency = await _settings.GetSettingValueAsync<string>("store.currencySymbol", ct) ?? "₹";

        var excelService = HttpContext.RequestServices.GetRequiredService<IExcelService>();
        var bytes = excelService.GenerateOrderInvoice(orderResult.Data, storeName, storeAddress, currency);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Invoice_{orderResult.Data.OrderNumber}.xlsx");
    }
}

// ============================================================
// DashboardController
// ============================================================
/// <summary>Dashboard statistics and heatmap data.</summary>
[Route("api/dashboard")]
[Authorize]
public class DashboardController : BaseApiController
{
    private readonly IOrderService _orders;
    private readonly IProductService _products;

    public DashboardController(IOrderService orders, IProductService products)
    { _orders = orders; _products = products; }

    [HttpGet("stats")]
    public async Task<IActionResult> Stats(CancellationToken ct)
        => Ok(await _orders.GetDashboardStatsAsync(ct));

    [HttpGet("heatmap")]
    public async Task<IActionResult> Heatmap(CancellationToken ct)
        => Ok(await _orders.GetActivityHeatmapAsync(ct));

    [HttpGet("reorder-suggestions")]
    public async Task<IActionResult> ReorderSuggestions(CancellationToken ct)
        => Ok(await _products.GetReorderSuggestionsAsync(ct));
}

// ============================================================
// CouponsController
// ============================================================
[Route("api/coupons")]
[Authorize]
public class CouponsController : BaseApiController
{
    private readonly ICouponService _coupons;
    public CouponsController(ICouponService coupons) => _coupons = coupons;

    [HttpGet]
    [RequireMenuPermission("Coupons", "View")]
    public async Task<IActionResult> GetAll([FromQuery] bool? isActive, CancellationToken ct)
        => Ok(await _coupons.GetCouponsAsync(isActive, ct));

    [HttpPost]
    [RequireMenuPermission("Coupons", "Add")]
    public async Task<IActionResult> Create([FromBody] CreateCouponRequest request, CancellationToken ct)
        => Ok(await _coupons.CreateCouponAsync(request, CurrentUserId, ct));

    [HttpPatch("{id:int}/toggle")]
    [RequireMenuPermission("Coupons", "Edit")]
    public async Task<IActionResult> Toggle(int id, [FromQuery] bool isActive, CancellationToken ct)
        => Ok(await _coupons.ToggleCouponAsync(id, isActive, ct));

    [HttpPost("validate")]
    [AllowAnonymous]
    public async Task<IActionResult> Validate([FromBody] ValidateCouponRequest request, CancellationToken ct)
        => Ok(await _coupons.ValidateCouponAsync(request, CurrentUserId == 0 ? null : CurrentUserId, ct));
}

// ============================================================
// ReportsController
// ============================================================
[Route("api/reports")]
[Authorize]
public class ReportsController : BaseApiController
{
    private readonly IReportService _reports;
    public ReportsController(IReportService reports) => _reports = reports;

    [HttpGet("sales")]
    [RequireMenuPermission("Reports", "View")]
    public async Task<IActionResult> Sales([FromQuery] DateTime startDate, [FromQuery] DateTime endDate,
        [FromQuery] int? categoryId, [FromQuery] int? staffId, CancellationToken ct)
        => Ok(await _reports.GetSalesReportAsync(new ReportFilterRequest(startDate, endDate, categoryId, staffId), ct));

    [HttpGet("sales/export")]
    [RequireMenuPermission("Reports", "View")]
    public async Task<IActionResult> ExportSales([FromQuery] DateTime startDate, [FromQuery] DateTime endDate, CancellationToken ct)
    {
        var bytes = await _reports.ExportSalesReportToExcelAsync(new ReportFilterRequest(startDate, endDate), ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SalesReport_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.xlsx");
    }

    [HttpGet("inventory")]
    [RequireMenuPermission("Reports", "View")]
    public async Task<IActionResult> Inventory([FromQuery] int? categoryId, CancellationToken ct)
        => Ok(await _reports.GetInventoryValuationAsync(categoryId, ct));

    [HttpGet("inventory/export")]
    [RequireMenuPermission("Reports", "View")]
    public async Task<IActionResult> ExportInventory([FromQuery] int? categoryId, CancellationToken ct)
    {
        var bytes = await _reports.ExportInventoryToExcelAsync(categoryId, ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Inventory.xlsx");
    }

    [HttpGet("staff")]
    [RequireMenuPermission("Reports", "View")]
    public async Task<IActionResult> Staff([FromQuery] DateTime startDate, [FromQuery] DateTime endDate, CancellationToken ct)
        => Ok(await _reports.GetStaffPerformanceAsync(new ReportFilterRequest(startDate, endDate), ct));
}

// ============================================================
// FeedbackController
// ============================================================
[Route("api/feedback")]
[Authorize]
public class FeedbackController : BaseApiController
{
    private readonly IFeedbackService _feedback;
    public FeedbackController(IFeedbackService feedback) => _feedback = feedback;

    [HttpGet("products/{productId:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProductReviews(int productId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        => Ok(await _feedback.GetReviewsAsync(productId, true, page, pageSize, ct));

    [HttpGet("pending")]
    [RequireMenuPermission("Feedback", "View")]
    public async Task<IActionResult> GetPending(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _feedback.GetPendingReviewsAsync(page, pageSize, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReviewRequest request, CancellationToken ct)
        => Ok(await _feedback.CreateReviewAsync(request, CurrentUserId, ct));

    [HttpPut("{reviewId:int}/moderate")]
    [RequireMenuPermission("Feedback", "Edit")]
    public async Task<IActionResult> Moderate(int reviewId, [FromBody] ModerateReviewRequest request, CancellationToken ct)
        => Ok(await _feedback.ModerateReviewAsync(reviewId, request, CurrentUserId, ct));
}

// ============================================================
// NotificationsController
// ============================================================
[Route("api/notifications")]
[Authorize]
public class NotificationsController : BaseApiController
{
    private readonly INotificationService _notifications;
    public NotificationsController(INotificationService notifications) => _notifications = notifications;

    [HttpGet]
    public async Task<IActionResult> GetMine([FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _notifications.GetNotificationsAsync(CurrentUserId, unreadOnly, page, pageSize, ct));

    [HttpPut("read")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
        => Ok(await _notifications.MarkReadAsync(CurrentUserId, null, ct));

    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct)
        => Ok(await _notifications.MarkReadAsync(CurrentUserId, id, ct));
}

// ============================================================
// MenusController
// ============================================================
[Route("api/menus")]
[Authorize]
public class MenusController : BaseApiController
{
    private readonly IMenuService _menus;
    public MenusController(IMenuService menus) => _menus = menus;

    [HttpGet]
    [RequireMenuPermission("Menus", "View")]
    public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(await _menus.GetAllMenusAsync(ct));

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken ct) => Ok(await _menus.GetUserMenusAsync(CurrentUserId, ct));

    [HttpGet("roles/{roleId:int}")]
    [RequireMenuPermission("Permissions", "View")]
    public async Task<IActionResult> GetRolePermissions(int roleId, CancellationToken ct)
        => Ok(await _menus.GetRolePermissionsAsync(roleId, ct));

    [HttpPost("permissions")]
    [RequireMenuPermission("Permissions", "Edit")]
    public async Task<IActionResult> SavePermission([FromBody] SavePermissionRequest request, CancellationToken ct)
        => Ok(await _menus.SavePermissionAsync(request, CurrentUserId, ct));
}

// ============================================================
// SettingsController
// ============================================================
[Route("api/settings")]
[Authorize]
public class SettingsController : BaseApiController
{
    private readonly ISettingsService _settings;
    public SettingsController(ISettingsService settings) => _settings = settings;

    [HttpGet]
    [RequireMenuPermission("Settings", "View")]
    public async Task<IActionResult> GetAll([FromQuery] string? category, CancellationToken ct)
        => Ok(await _settings.GetSettingsAsync(category, ct));

    [HttpPut]
    [RequireMenuPermission("Settings", "Edit")]
    public async Task<IActionResult> Update([FromBody] UpdateSettingRequest request, CancellationToken ct)
        => Ok(await _settings.UpdateSettingAsync(request, CurrentUserId, ct));
}

// ============================================================
// AuditController
// ============================================================
[Route("api/audit")]
[Authorize(Roles = "SuperAdmin,Admin")]
public class AuditController : BaseApiController
{
    private readonly IAuditService _audit;
    public AuditController(IAuditService audit) => _audit = audit;

    [HttpGet]
    [RequireMenuPermission("Audit Trail", "View")]
    public async Task<IActionResult> GetLogs(
        [FromQuery] string? tableName, [FromQuery] string? recordId,
        [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
        => Ok(await _audit.GetAuditLogsAsync(tableName, recordId, startDate, endDate, page, pageSize, ct));
}

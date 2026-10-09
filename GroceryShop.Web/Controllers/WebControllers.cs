using System.Security.Claims;
using GroceryShop.Application.DTOs;
using GroceryShop.Application.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GroceryShop.Web.Controllers;

public class BaseWebController : Controller
{
    protected int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    protected string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "";

    protected void SetSuccess(string msg) => TempData["Success"] = msg;
    protected void SetError(string msg) => TempData["Error"] = msg;
}

// ============================================================
// AuthController
// ============================================================
public class AuthController : BaseWebController
{
    private readonly IAuthService _auth;
    private readonly IMenuService _menus;

    public AuthController(IAuthService auth, IMenuService menus)
    { _auth = auth; _menus = menus; }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginRequest model, string? returnUrl = null, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _auth.LoginAsync(model, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
        if (!result.Success)
        {
            ModelState.AddModelError("", result.Message ?? "Login failed.");
            return View(model);
        }

        var user = result.Data!.User;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.RoleName),
            new("roleId", user.RoleId.ToString()),
            new("avatarUrl", user.AvatarUrl ?? ""),
            new("refreshToken", result.Data.RefreshToken)
        };

        var identity  = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var refreshToken = User.FindFirstValue("refreshToken");
        if (!string.IsNullOrEmpty(refreshToken))
            await _auth.LogoutAsync(refreshToken, ct);
        await HttpContext.SignOutAsync();
        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}

// ============================================================
// DashboardController
// ============================================================
[Authorize]
public class DashboardController : BaseWebController
{
    private readonly IOrderService _orders;
    private readonly IProductService _products;
    private readonly IMenuService _menus;

    public DashboardController(IOrderService orders, IProductService products, IMenuService menus)
    { _orders = orders; _products = products; _menus = menus; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var stats = (await _orders.GetDashboardStatsAsync(ct)).Data;
        var heatmap = (await _orders.GetActivityHeatmapAsync(ct)).Data?.ToList() ?? [];
        var reorder = (await _products.GetReorderSuggestionsAsync(ct)).Data?.ToList() ?? [];
        var menus   = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data ?? [];

        ViewBag.DashboardStats = stats;
        ViewBag.Heatmap        = heatmap;
        ViewBag.Reorder        = reorder;
        ViewBag.NavMenus       = menus;
        return View();
    }
}

// ============================================================
// ProductsController (Web)
// ============================================================
[Authorize]
public class ProductsController : BaseWebController
{
    private readonly IProductService _products;
    private readonly ICategoryService _categories;
    private readonly IMenuService _menus;
    private readonly IFileStorageService _storage;

    public ProductsController(IProductService products, ICategoryService categories,
        IMenuService menus, IFileStorageService storage)
    { _products = products; _categories = categories; _menus = menus; _storage = storage; }

    public async Task<IActionResult> Index(
        int? categoryId, string? search, bool? isActive, bool lowStock = false,
        int page = 1, int pageSize = 20, string sortBy = "CreatedAt", bool sortDesc = true,
        CancellationToken ct = default)
    {
        var products = await _products.GetProductsAsync(categoryId, search, isActive, lowStock, page, pageSize, sortBy, sortDesc, ct);
        var categories = await _categories.GetCategoriesAsync(false, ct);

        ViewBag.Categories  = categories.Data;
        ViewBag.NavMenus    = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        ViewBag.Filter      = new { categoryId, search, isActive, lowStock, sortBy, sortDesc };
        return View(products.Data);
    }

    public async Task<IActionResult> Create(CancellationToken ct)
    {
        ViewBag.Categories = (await _categories.GetCategoriesAsync(false, ct)).Data;
        ViewBag.NavMenus   = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateProductRequest model, IFormFile? primaryImage, CancellationToken ct)
    {
        if (!ModelState.IsValid) { ViewBag.Categories = (await _categories.GetCategoriesAsync(false, ct)).Data; return View(model); }

        var result = await _products.CreateProductAsync(model, CurrentUserId, ct);
        if (!result.Success) { SetError(result.Message ?? "Error creating product."); return View(model); }

        if (primaryImage != null && primaryImage.Length > 0)
        {
            string url = await _storage.UploadAsync(primaryImage.OpenReadStream(), primaryImage.FileName, "products", ct);
            await _products.AddProductImageAsync(result.Data, url, true, 0, ct);
        }

        SetSuccess("Product created successfully.");
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var product = (await _products.GetProductByIdAsync(id, ct)).Data;
        if (product == null) return NotFound();
        ViewBag.Categories = (await _categories.GetCategoriesAsync(false, ct)).Data;
        ViewBag.NavMenus   = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateProductRequest model, CancellationToken ct)
    {
        var result = await _products.UpdateProductAsync(id, model, CurrentUserId, ct);
        if (result.Success) SetSuccess("Product updated."); else SetError(result.Message ?? "Error.");
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _products.DeleteProductAsync(id, CurrentUserId, ct);
        SetSuccess("Product deleted.");
        return RedirectToAction("Index");
    }
}

// ============================================================
// OrdersController (Web)
// ============================================================
[Authorize]
public class OrdersController : BaseWebController
{
    private readonly IOrderService _orders;
    private readonly IMenuService _menus;
    private readonly ISettingsService _settings;
    private readonly IExcelService _excel;

    public OrdersController(IOrderService orders, IMenuService menus,
        ISettingsService settings, IExcelService excel)
    { _orders = orders; _menus = menus; _settings = settings; _excel = excel; }

    public async Task<IActionResult> Index(
        string? status, string? search, DateTime? startDate, DateTime? endDate,
        int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        var orders = await _orders.GetOrdersAsync(null, status, startDate, endDate, search, page, pageSize, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        ViewBag.Filter   = new { status, search, startDate, endDate };
        return View(orders.Data);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var order = (await _orders.GetOrderByIdAsync(id, ct)).Data;
        if (order == null) return NotFound();
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status, string? note, CancellationToken ct)
    {
        var result = await _orders.UpdateOrderStatusAsync(id, new UpdateOrderStatusRequest(status, note), CurrentUserId, ct);
        if (result.Success) SetSuccess($"Status updated to {status}."); else SetError(result.Message ?? "Error.");
        return RedirectToAction("Details", new { id });
    }

    public async Task<IActionResult> Invoice(int id, CancellationToken ct)
    {
        var order = (await _orders.GetOrderByIdAsync(id, ct)).Data;
        if (order == null) return NotFound();
        string storeName    = await _settings.GetSettingValueAsync<string>("store.name", ct) ?? "GroceryShop";
        string storeAddress = await _settings.GetSettingValueAsync<string>("store.address", ct) ?? "";
        string currency     = await _settings.GetSettingValueAsync<string>("store.currencySymbol", ct) ?? "₹";
        var bytes = _excel.GenerateOrderInvoice(order, storeName, storeAddress, currency);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Invoice_{order.OrderNumber}.xlsx");
    }
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request, CancellationToken ct)
    {
        var result = await _orders.CreateOrderAsync(request, CurrentUserId, ct);
        if (result.Success) return Json(new { success = true, url = Url.Action("Details", new { id = result.Data.OrderId }) });
        return Json(new { success = false, message = result.Message });
    }
}

// ============================================================
// UsersController (Web)
// ============================================================
[Authorize(Roles = "SuperAdmin,Admin")]
public class UsersController : BaseWebController
{
    private readonly IUserService _users;
    private readonly IMenuService _menus;

    public UsersController(IUserService users, IMenuService menus)
    { _users = users; _menus = menus; }

    public async Task<IActionResult> Index(int? roleId, bool? isActive, string? search, int page = 1, CancellationToken ct = default)
    {
        var users = await _users.GetUsersAsync(roleId, isActive, search, page, 20, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(users.Data);
    }

    public async Task<IActionResult> Create(CancellationToken ct)
    {
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserRequest model, CancellationToken ct)
    {
        var result = await _users.CreateUserAsync(model, CurrentUserId, ct);
        if (result.Success) SetSuccess("User created."); else SetError(result.Message ?? "Error.");
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var user = await _users.GetUserByIdAsync(id, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(user.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateUserRequest model, CancellationToken ct)
    {
        await _users.UpdateUserAsync(id, model, CurrentUserId, ct);
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _users.DeleteUserAsync(id, CurrentUserId, ct);
        return RedirectToAction("Index");
    }
}

// ============================================================
// ReportsController (Web)
// ============================================================
[Authorize(Roles = "SuperAdmin,Admin")]
public class ReportsController : BaseWebController
{
    private readonly IReportService _reports;
    private readonly IMenuService _menus;

    public ReportsController(IReportService reports, IMenuService menus)
    { _reports = reports; _menus = menus; }

    public async Task<IActionResult> Sales(DateTime? startDate, DateTime? endDate, CancellationToken ct)
    {
        startDate ??= DateTime.UtcNow.AddDays(-30);
        endDate   ??= DateTime.UtcNow;
        var report = await _reports.GetSalesReportAsync(new ReportFilterRequest(startDate.Value, endDate.Value), ct);
        ViewBag.StartDate = startDate;
        ViewBag.EndDate   = endDate;
        ViewBag.NavMenus  = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(report.Data);
    }

    public async Task<IActionResult> Inventory(int? categoryId, CancellationToken ct)
    {
        var data = await _reports.GetInventoryValuationAsync(categoryId, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(data.Data);
    }

    public async Task<IActionResult> ExportSales(DateTime startDate, DateTime endDate, CancellationToken ct)
    {
        var bytes = await _reports.ExportSalesReportToExcelAsync(new ReportFilterRequest(startDate, endDate), ct);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"SalesReport_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.xlsx");
    }

    public async Task<IActionResult> Staff(DateTime? startDate, DateTime? endDate, CancellationToken ct)
    {
        startDate ??= DateTime.UtcNow.AddDays(-30);
        endDate   ??= DateTime.UtcNow;
        var report = await _reports.GetStaffPerformanceAsync(new ReportFilterRequest(startDate.Value, endDate.Value), ct);
        ViewBag.StartDate = startDate;
        ViewBag.EndDate   = endDate;
        ViewBag.NavMenus  = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(report.Data);
    }
}

// ============================================================
// SettingsController (Web)
// ============================================================
[Authorize(Roles = "SuperAdmin,Admin")]
public class SettingsController : BaseWebController
{
    private readonly ISettingsService _settings;
    private readonly IMenuService _menus;

    public SettingsController(ISettingsService settings, IMenuService menus)
    { _settings = settings; _menus = menus; }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var settings = await _settings.GetSettingsAsync(null, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(settings.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(string settingKey, string? settingValue, CancellationToken ct)
    {
        await _settings.UpdateSettingAsync(new UpdateSettingRequest(settingKey, settingValue), CurrentUserId, ct);
        SetSuccess("Setting saved.");
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View();
    }
}

// ============================================================
// FeedbackController (Web)
// ============================================================
[Authorize(Roles = "SuperAdmin,Admin")]
public class FeedbackController : BaseWebController
{
    private readonly IFeedbackService _feedback;
    private readonly IMenuService _menus;

    public FeedbackController(IFeedbackService feedback, IMenuService menus)
    { _feedback = feedback; _menus = menus; }

    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        var reviews = await _feedback.GetPendingReviewsAsync(page, 20, ct);
        ViewBag.NavMenus = (await _menus.GetUserMenusAsync(CurrentUserId, ct)).Data;
        return View(reviews.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Moderate(int id, bool approved, CancellationToken ct)
    {
        await _feedback.ModerateReviewAsync(id, new ModerateReviewRequest(approved, !approved), CurrentUserId, ct);
        SetSuccess(approved ? "Review approved." : "Review hidden.");
        return RedirectToAction("Index");
    }

    [HttpGet] public IActionResult Create() => View();
    [HttpGet] public IActionResult Edit(int id) => View();
    [HttpPost] public IActionResult Delete(int id) => RedirectToAction("Index");
}

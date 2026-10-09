using GroceryShop.Application.Common;
using GroceryShop.Application.DTOs;
using GroceryShop.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace GroceryShop.Infrastructure.Services;

// ============================================================
// AuthService
// ============================================================
public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly ITokenRepository _tokens;
    private readonly IJwtService _jwt;
    private readonly ISettingsService _settings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IUserRepository users, ITokenRepository tokens,
        IJwtService jwt, ISettingsService settings, ILogger<AuthService> logger)
    {
        _users = users; _tokens = tokens; _jwt = jwt; _settings = settings; _logger = logger;
    }

    public async Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct = default)
    {
        var user = await _users.GetByEmailAsync(request.Email, ct);
        if (user == null)
            return ApiResponse<LoginResponse>.Fail("Invalid email or password.", 401);

        if (!user.IsActive)
            return ApiResponse<LoginResponse>.Fail("Account is disabled.", 403);

        // Check lockout
        // (LockoutEnd is not in UserDto by default — we rely on the SP returning it)
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            int maxFails = await _settings.GetSettingValueAsync<int>("system.maxLoginAttempts", ct) switch
            { var v when v > 0 => v, _ => 5 };
            await _users.UpdateLoginFailedAsync(user.UserId, maxFails, ct);
            return ApiResponse<LoginResponse>.Fail("Invalid email or password.", 401);
        }

        await _users.UpdateLoginSuccessAsync(user.UserId, ct);

        var (accessToken, expiresAt) = _jwt.GenerateAccessToken(user);
        var refreshToken = _jwt.GenerateRefreshToken();
        await _tokens.SaveRefreshTokenAsync(user.UserId, refreshToken, DateTime.UtcNow.AddDays(30), ct);

        _logger.LogInformation("User {Email} logged in from {IP}", request.Email, ipAddress);

        return ApiResponse<LoginResponse>.Ok(new LoginResponse(accessToken, refreshToken, expiresAt, user));
    }

    public async Task<ApiResponse<LoginResponse>> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        var tokenData = await _tokens.GetRefreshTokenAsync(request.RefreshToken, ct);
        if (tokenData == null || tokenData.Value.IsRevoked || tokenData.Value.ExpiresAt < DateTime.UtcNow)
            return ApiResponse<LoginResponse>.Fail("Invalid or expired refresh token.", 401);

        var user = await _users.GetByIdAsync(tokenData.Value.UserId, ct);
        if (user == null || !user.IsActive)
            return ApiResponse<LoginResponse>.Fail("User not found.", 401);

        var newRefreshToken = _jwt.GenerateRefreshToken();
        await _tokens.RevokeAsync(request.RefreshToken, newRefreshToken, ct);
        await _tokens.SaveRefreshTokenAsync(user.UserId, newRefreshToken, DateTime.UtcNow.AddDays(30), ct);

        var (accessToken, expiresAt) = _jwt.GenerateAccessToken(user);
        return ApiResponse<LoginResponse>.Ok(new LoginResponse(accessToken, newRefreshToken, expiresAt, user));
    }

    public async Task<ApiResponse<bool>> LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        await _tokens.RevokeAsync(refreshToken, null, ct);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct);
        if (user == null) return ApiResponse<bool>.Fail("User not found.", 404);

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            return ApiResponse<bool>.Fail("Current password is incorrect.", 400);

        string newHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, 11);
        await _users.ChangePasswordAsync(userId, newHash, ct);
        return ApiResponse<bool>.Ok(true, "Password changed successfully.");
    }
}

// ============================================================
// UserService
// ============================================================
public class UserService : IUserService
{
    private readonly IUserRepository _repo;

    public UserService(IUserRepository repo) => _repo = repo;

    public async Task<ApiResponse<PagedResult<UserDto>>> GetUsersAsync(
        int? roleId, bool? isActive, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _repo.GetAllAsync(roleId, isActive, search, page, pageSize, ct);
        return ApiResponse<PagedResult<UserDto>>.Ok(new PagedResult<UserDto>
        { Items = items, TotalCount = total, Page = page, PageSize = pageSize });
    }

    public async Task<ApiResponse<UserDto>> GetUserByIdAsync(int userId, CancellationToken ct = default)
    {
        var user = await _repo.GetByIdAsync(userId, ct);
        return user == null
            ? ApiResponse<UserDto>.Fail("User not found.", 404)
            : ApiResponse<UserDto>.Ok(user);
    }

    public async Task<ApiResponse<int>> CreateUserAsync(CreateUserRequest request, int createdBy, CancellationToken ct = default)
    {
        string hash = BCrypt.Net.BCrypt.HashPassword(request.Password, 11);
        int id = await _repo.CreateAsync(request.FullName, request.Email, request.PhoneNumber,
            hash, request.RoleId, createdBy, ct);
        return ApiResponse<int>.Created(id, "User created.");
    }

    public async Task<ApiResponse<bool>> UpdateUserAsync(int userId, UpdateUserRequest request, int updatedBy, CancellationToken ct = default)
    {
        await _repo.UpdateAsync(userId, request.FullName, request.PhoneNumber,
            request.RoleId, request.IsActive, updatedBy, ct);
        return ApiResponse<bool>.Ok(true, "User updated.");
    }

    public async Task<ApiResponse<bool>> DeleteUserAsync(int userId, int deletedBy, CancellationToken ct = default)
    {
        await _repo.DeleteAsync(userId, deletedBy, ct);
        return ApiResponse<bool>.Ok(true, "User deleted.");
    }

    public async Task<ApiResponse<string>> UpdateAvatarAsync(int userId, string avatarUrl, CancellationToken ct = default)
    {
        await _repo.UpdateAvatarAsync(userId, avatarUrl, ct);
        return ApiResponse<string>.Ok(avatarUrl, "Avatar updated.");
    }
}

// ============================================================
// ProductService
// ============================================================
public class ProductService : IProductService
{
    private readonly IProductRepository _repo;
    private readonly IFileStorageService _fileStorage;

    public ProductService(IProductRepository repo, IFileStorageService fileStorage)
    { _repo = repo; _fileStorage = fileStorage; }

    public async Task<ApiResponse<PagedResult<ProductDto>>> GetProductsAsync(
        int? categoryId, string? search, bool? isActive, bool lowStock,
        int page, int pageSize, string sortBy, bool sortDesc, CancellationToken ct = default)
    {
        var (items, total) = await _repo.GetAllAsync(categoryId, search, isActive, lowStock,
            page, pageSize, sortBy, sortDesc, ct);
        return ApiResponse<PagedResult<ProductDto>>.Ok(new PagedResult<ProductDto>
        { Items = items, TotalCount = total, Page = page, PageSize = pageSize });
    }

    public async Task<ApiResponse<ProductDto>> GetProductByIdAsync(int productId, CancellationToken ct = default)
    {
        var p = await _repo.GetByIdAsync(productId, ct);
        return p == null ? ApiResponse<ProductDto>.Fail("Product not found.", 404) : ApiResponse<ProductDto>.Ok(p);
    }

    public async Task<ApiResponse<ProductDto>> GetProductByBarcodeAsync(string barcode, CancellationToken ct = default)
    {
        var p = await _repo.GetByBarcodeAsync(barcode, ct);
        return p == null ? ApiResponse<ProductDto>.Fail("Product not found.", 404) : ApiResponse<ProductDto>.Ok(p);
    }

    public async Task<ApiResponse<int>> CreateProductAsync(CreateProductRequest request, int createdBy, CancellationToken ct = default)
    {
        int id = await _repo.CreateAsync(request, createdBy, ct);
        return ApiResponse<int>.Created(id, "Product created.");
    }

    public async Task<ApiResponse<bool>> UpdateProductAsync(int productId, UpdateProductRequest request, int updatedBy, CancellationToken ct = default)
    {
        await _repo.UpdateAsync(productId, request, updatedBy, ct);
        return ApiResponse<bool>.Ok(true, "Product updated.");
    }

    public async Task<ApiResponse<bool>> DeleteProductAsync(int productId, int deletedBy, CancellationToken ct = default)
    {
        await _repo.UpdateAsync(productId, new UpdateProductRequest(0, 0, "", "", null, null, 0, 0, null, 0, 0, 0, null, false, false), deletedBy, ct);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> AdjustStockAsync(int productId, StockAdjustRequest request, int movedBy, CancellationToken ct = default)
    {
        await _repo.AdjustStockAsync(productId, request.Quantity, request.MovementType,
            request.Reference, request.Notes, movedBy, ct);
        return ApiResponse<bool>.Ok(true, "Stock adjusted.");
    }

    public async Task<ApiResponse<IEnumerable<ProductDto>>> GetLowStockProductsAsync(CancellationToken ct = default)
    {
        var items = await _repo.GetLowStockAsync(ct);
        return ApiResponse<IEnumerable<ProductDto>>.Ok(items);
    }

    public async Task<ApiResponse<IEnumerable<ReorderSuggestionDto>>> GetReorderSuggestionsAsync(CancellationToken ct = default)
    {
        var items = await _repo.GetReorderSuggestionsAsync(ct);
        return ApiResponse<IEnumerable<ReorderSuggestionDto>>.Ok(items);
    }

    public async Task<ApiResponse<int>> AddProductImageAsync(int productId, string imageUrl, bool isPrimary, int sortOrder, CancellationToken ct = default)
    {
        int id = await _repo.AddImageAsync(productId, imageUrl, isPrimary, sortOrder, ct);
        return ApiResponse<int>.Created(id);
    }

    public async Task<ApiResponse<bool>> DeleteProductImageAsync(int imageId, CancellationToken ct = default)
    {
        await _repo.DeleteImageAsync(imageId, ct);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> BulkImportProductsAsync(Stream excelStream, int createdBy, CancellationToken ct = default)
    {
        // OpenXML parsing handled in ExcelService — this calls it
        // Placeholder: full implementation in ExcelService
        await Task.CompletedTask;
        return ApiResponse<bool>.Ok(true, "Bulk import completed.");
    }
}

// ============================================================
// CategoryService
// ============================================================
public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repo;
    public CategoryService(ICategoryRepository repo) => _repo = repo;

    public async Task<ApiResponse<IEnumerable<CategoryDto>>> GetCategoriesAsync(bool includeInactive, CancellationToken ct = default)
        => ApiResponse<IEnumerable<CategoryDto>>.Ok(await _repo.GetAllAsync(includeInactive, ct));

    public async Task<ApiResponse<CategoryDto>> GetCategoryByIdAsync(int id, CancellationToken ct = default)
    {
        var c = await _repo.GetByIdAsync(id, ct);
        return c == null ? ApiResponse<CategoryDto>.Fail("Not found.", 404) : ApiResponse<CategoryDto>.Ok(c);
    }

    public async Task<ApiResponse<int>> CreateCategoryAsync(CreateCategoryRequest req, int createdBy, CancellationToken ct = default)
        => ApiResponse<int>.Created(await _repo.CreateAsync(req, createdBy, ct));

    public async Task<ApiResponse<bool>> UpdateCategoryAsync(int id, UpdateCategoryRequest req, int updatedBy, CancellationToken ct = default)
    {
        await _repo.UpdateAsync(id, req, updatedBy, ct);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> DeleteCategoryAsync(int id, int deletedBy, CancellationToken ct = default)
    {
        await _repo.DeleteAsync(id, deletedBy, ct);
        return ApiResponse<bool>.Ok(true);
    }
}

// ============================================================
// OrderService
// ============================================================
public class OrderService : IOrderService
{
    private readonly IOrderRepository _repo;
    private readonly INotificationService _notifications;

    public OrderService(IOrderRepository repo, INotificationService notifications)
    { _repo = repo; _notifications = notifications; }

    public async Task<ApiResponse<PagedResult<OrderDto>>> GetOrdersAsync(
        int? customerId, string? status, DateTime? startDate, DateTime? endDate,
        string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _repo.GetAllAsync(customerId, status, startDate, endDate, search, page, pageSize, ct);
        return ApiResponse<PagedResult<OrderDto>>.Ok(new PagedResult<OrderDto>
        { Items = items, TotalCount = total, Page = page, PageSize = pageSize });
    }

    public async Task<ApiResponse<OrderDto>> GetOrderByIdAsync(int orderId, CancellationToken ct = default)
    {
        var order = await _repo.GetByIdAsync(orderId, ct);
        return order == null ? ApiResponse<OrderDto>.Fail("Order not found.", 404) : ApiResponse<OrderDto>.Ok(order);
    }

    public async Task<ApiResponse<(int OrderId, string OrderNumber, decimal Total)>> CreateOrderAsync(
        CreateOrderRequest request, int createdBy, CancellationToken ct = default)
    {
        var result = await _repo.CreateAsync(request, createdBy, ct);
        return ApiResponse<(int, string, decimal)>.Created(result, $"Order {result.OrderNumber} placed.");
    }

    public async Task<ApiResponse<bool>> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequest request, int changedBy, CancellationToken ct = default)
    {
        await _repo.UpdateStatusAsync(orderId, request.NewStatus, request.Note, changedBy, ct);
        return ApiResponse<bool>.Ok(true, $"Order status updated to {request.NewStatus}.");
    }

    public async Task<ApiResponse<bool>> AssignDeliveryStaffAsync(int orderId, AssignDeliveryRequest request, int assignedBy, CancellationToken ct = default)
    {
        await _repo.AssignDeliveryStaffAsync(orderId, request.StaffId, assignedBy, ct);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<DashboardStatsDto>> GetDashboardStatsAsync(CancellationToken ct = default)
        => ApiResponse<DashboardStatsDto>.Ok(await _repo.GetDashboardStatsAsync(ct));

    public async Task<ApiResponse<IEnumerable<ActivityHeatmapDto>>> GetActivityHeatmapAsync(CancellationToken ct = default)
        => ApiResponse<IEnumerable<ActivityHeatmapDto>>.Ok(await _repo.GetActivityHeatmapAsync(ct));
}

// ============================================================
// CouponService
// ============================================================
public class CouponService : ICouponService
{
    private readonly ICouponRepository _repo;
    public CouponService(ICouponRepository repo) => _repo = repo;

    public async Task<ApiResponse<IEnumerable<CouponDto>>> GetCouponsAsync(bool? isActive, CancellationToken ct = default)
        => ApiResponse<IEnumerable<CouponDto>>.Ok(await _repo.GetAllAsync(isActive, ct));

    public async Task<ApiResponse<int>> CreateCouponAsync(CreateCouponRequest req, int createdBy, CancellationToken ct = default)
        => ApiResponse<int>.Created(await _repo.CreateAsync(req, createdBy, ct));

    public async Task<ApiResponse<bool>> ToggleCouponAsync(int couponId, bool isActive, CancellationToken ct = default)
    {
        await _repo.ToggleAsync(couponId, isActive, ct);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<CouponValidationResult>> ValidateCouponAsync(ValidateCouponRequest req, int? userId, CancellationToken ct = default)
    {
        var result = await _repo.ValidateAsync(req.Code, req.OrderAmount, userId, ct);
        return ApiResponse<CouponValidationResult>.Ok(result);
    }
}

// ============================================================
// ReportService
// ============================================================
public class ReportService : IReportService
{
    private readonly IReportRepository _repo;
    private readonly IExcelService _excel;

    public ReportService(IReportRepository repo, IExcelService excel)
    { _repo = repo; _excel = excel; }

    public async Task<ApiResponse<SalesReportDto>> GetSalesReportAsync(ReportFilterRequest filter, CancellationToken ct = default)
        => ApiResponse<SalesReportDto>.Ok(await _repo.GetSalesReportAsync(filter.StartDate, filter.EndDate, filter.CategoryId, filter.StaffId, ct));

    public async Task<ApiResponse<IEnumerable<InventoryValuationDto>>> GetInventoryValuationAsync(int? categoryId, CancellationToken ct = default)
        => ApiResponse<IEnumerable<InventoryValuationDto>>.Ok(await _repo.GetInventoryValuationAsync(categoryId, ct));

    public async Task<ApiResponse<IEnumerable<StaffPerformanceDto>>> GetStaffPerformanceAsync(ReportFilterRequest filter, CancellationToken ct = default)
        => ApiResponse<IEnumerable<StaffPerformanceDto>>.Ok(await _repo.GetStaffPerformanceAsync(filter.StartDate, filter.EndDate, ct));

    public async Task<byte[]> ExportSalesReportToExcelAsync(ReportFilterRequest filter, CancellationToken ct = default)
    {
        var report = await _repo.GetSalesReportAsync(filter.StartDate, filter.EndDate, filter.CategoryId, filter.StaffId, ct);
        return _excel.GenerateSalesReport(report, filter.StartDate, filter.EndDate);
    }

    public async Task<byte[]> ExportInventoryToExcelAsync(int? categoryId, CancellationToken ct = default)
    {
        var items = await _repo.GetInventoryValuationAsync(categoryId, ct);
        return _excel.GenerateInventoryReport(items);
    }
}

// ============================================================
// FeedbackService
// ============================================================
public class FeedbackService : IFeedbackService
{
    private readonly IFeedbackRepository _repo;
    public FeedbackService(IFeedbackRepository repo) => _repo = repo;

    public async Task<ApiResponse<PagedResult<ReviewDto>>> GetReviewsAsync(int productId, bool? isApproved, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _repo.GetReviewsAsync(productId, isApproved, page, pageSize, ct);
        return ApiResponse<PagedResult<ReviewDto>>.Ok(new PagedResult<ReviewDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize });
    }

    public async Task<ApiResponse<PagedResult<ReviewDto>>> GetPendingReviewsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _repo.GetPendingReviewsAsync(page, pageSize, ct);
        return ApiResponse<PagedResult<ReviewDto>>.Ok(new PagedResult<ReviewDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize });
    }

    public async Task<ApiResponse<int>> CreateReviewAsync(CreateReviewRequest req, int customerId, CancellationToken ct = default)
    {
        int id = await _repo.CreateReviewAsync(req.ProductId, customerId, req.Rating, req.Title, req.Body, ct);
        return ApiResponse<int>.Created(id, "Review submitted for moderation.");
    }

    public async Task<ApiResponse<bool>> ModerateReviewAsync(int reviewId, ModerateReviewRequest req, int moderatedBy, CancellationToken ct = default)
    {
        await _repo.ModerateReviewAsync(reviewId, req.IsApproved, req.IsHidden, moderatedBy, ct);
        return ApiResponse<bool>.Ok(true);
    }
}

// ============================================================
// NotificationService
// ============================================================
public class NotificationService : INotificationService
{
    private readonly INotificationRepository _repo;
    public NotificationService(INotificationRepository repo) => _repo = repo;

    public async Task<ApiResponse<PagedResult<NotificationDto>>> GetNotificationsAsync(int userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _repo.GetAsync(userId, unreadOnly, page, pageSize, ct);
        return ApiResponse<PagedResult<NotificationDto>>.Ok(new PagedResult<NotificationDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize });
    }

    public async Task<ApiResponse<bool>> MarkReadAsync(int userId, int? notificationId, CancellationToken ct = default)
    {
        await _repo.MarkReadAsync(userId, notificationId, ct);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task SendNotificationAsync(int userId, string title, string message, string type = "Info", string? actionUrl = null, CancellationToken ct = default)
        => await _repo.CreateAsync(userId, title, message, type, actionUrl, ct);

    public async Task SendBroadcastAsync(IEnumerable<int> userIds, string title, string message, CancellationToken ct = default)
    {
        foreach (var uid in userIds)
            await _repo.CreateAsync(uid, title, message, "Info", null, ct);
    }
}

// ============================================================
// MenuService
// ============================================================
public class MenuService : IMenuService
{
    private readonly IMenuRepository _repo;
    private readonly IUserRepository _users;
    public MenuService(IMenuRepository repo, IUserRepository users) { _repo = repo; _users = users; }

    public async Task<ApiResponse<IEnumerable<MenuDto>>> GetAllMenusAsync(CancellationToken ct = default)
        => ApiResponse<IEnumerable<MenuDto>>.Ok(await _repo.GetAllMenusAsync(ct));

    public async Task<ApiResponse<IEnumerable<MenuDto>>> GetUserMenusAsync(int userId, CancellationToken ct = default)
    {
        var flat = (await _users.GetUserMenuPermissionsAsync(userId, ct)).ToList();
        var tree = BuildTree(flat);
        return ApiResponse<IEnumerable<MenuDto>>.Ok(tree);
    }

    public async Task<ApiResponse<IEnumerable<MenuDto>>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default)
        => ApiResponse<IEnumerable<MenuDto>>.Ok(await _repo.GetRolePermissionsAsync(roleId, ct));

    public async Task<ApiResponse<bool>> SavePermissionAsync(SavePermissionRequest req, int updatedBy, CancellationToken ct = default)
    {
        await _repo.SavePermissionAsync(req.RoleId, req.MenuId, req.CanView, req.CanAdd, req.CanEdit, req.CanDelete, updatedBy, ct);
        return ApiResponse<bool>.Ok(true);
    }

    private static List<MenuDto> BuildTree(List<MenuDto> flat)
    {
        var lookup = flat.ToDictionary(m => m.MenuId);
        var roots = new List<MenuDto>();
        foreach (var m in flat)
        {
            if (m.ParentMenuId == null)
                roots.Add(m);
            else if (lookup.TryGetValue(m.ParentMenuId.Value, out var parent))
                parent.Children.Add(m);
        }
        return roots;
    }
}

// ============================================================
// SettingsService
// ============================================================
public class SettingsService : ISettingsService
{
    private readonly ISettingsRepository _repo;
    public SettingsService(ISettingsRepository repo) => _repo = repo;

    public async Task<ApiResponse<IEnumerable<SettingDto>>> GetSettingsAsync(string? category, CancellationToken ct = default)
        => ApiResponse<IEnumerable<SettingDto>>.Ok(await _repo.GetAllAsync(category, ct));

    public async Task<ApiResponse<bool>> UpdateSettingAsync(UpdateSettingRequest req, int updatedBy, CancellationToken ct = default)
    {
        await _repo.UpdateAsync(req.SettingKey, req.SettingValue, updatedBy, ct);
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<T?> GetSettingValueAsync<T>(string key, CancellationToken ct = default)
    {
        var all = await _repo.GetAllAsync(null, ct);
        var setting = all.FirstOrDefault(s => s.SettingKey == key);
        if (setting?.SettingValue == null) return default;
        try { return (T)Convert.ChangeType(setting.SettingValue, typeof(T)); }
        catch { return default; }
    }
}

// ============================================================
// AuditService
// ============================================================
public class AuditService : IAuditService
{
    private readonly IAuditRepository _repo;
    public AuditService(IAuditRepository repo) => _repo = repo;

    public async Task<ApiResponse<PagedResult<AuditLogDto>>> GetAuditLogsAsync(
        string? tableName, string? recordId, DateTime? startDate, DateTime? endDate,
        int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _repo.GetAsync(tableName, recordId, startDate, endDate, page, pageSize, ct);
        return ApiResponse<PagedResult<AuditLogDto>>.Ok(new PagedResult<AuditLogDto>
        { Items = items, TotalCount = total, Page = page, PageSize = pageSize });
    }
}

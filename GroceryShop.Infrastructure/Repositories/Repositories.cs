using Dapper;
using GroceryShop.Application.DTOs;
using GroceryShop.Application.Interfaces;
using GroceryShop.Infrastructure.Data;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace GroceryShop.Infrastructure.Repositories;

// ============================================================
// UserRepository
// ============================================================
public class UserRepository : BaseRepository, IUserRepository
{
    public UserRepository(IDbConnectionFactory factory, ILogger<UserRepository> logger)
        : base(factory, logger) { }

    public Task<UserDto?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        QuerySingleSpAsync<UserDto>("usp_GetUserByEmail", new { Email = email }, ct);

    public Task<UserDto?> GetByIdAsync(int userId, CancellationToken ct = default) =>
        QuerySingleSpAsync<UserDto>("usp_GetUserById", new { UserId = userId }, ct);

    public async Task<(IEnumerable<UserDto> Items, int TotalCount)> GetAllAsync(
        int? roleId, bool? isActive, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var items = await QuerySpAsync<UserDto>("usp_GetAllUsers",
            new { RoleId = roleId, IsActive = isActive, Search = search, Page = page, PageSize = pageSize }, ct);
        var list = items.ToList();
        return (list, list.FirstOrDefault()?.TotalCount ?? 0);
    }

    public async Task<int> CreateAsync(string fullName, string email, string? phone, string passwordHash, int roleId, int? createdBy, CancellationToken ct = default)
    {
        var result = await QuerySingleSpAsync<dynamic>("usp_CreateUser",
            new { FullName = fullName, Email = email, PhoneNumber = phone, PasswordHash = passwordHash, RoleId = roleId, CreatedBy = createdBy }, ct);
        return (int)(result?.UserId ?? 0);
    }

    public Task UpdateAsync(int userId, string fullName, string? phone, int roleId, bool isActive, int? updatedBy, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_UpdateUser", new { UserId = userId, FullName = fullName, PhoneNumber = phone, RoleId = roleId, IsActive = isActive, UpdatedBy = updatedBy }, ct);

    public Task DeleteAsync(int userId, int? deletedBy, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_DeleteUser", new { UserId = userId, DeletedBy = deletedBy }, ct);

    public Task UpdateLoginSuccessAsync(int userId, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_UpdateLoginSuccess", new { UserId = userId }, ct);

    public Task UpdateLoginFailedAsync(int userId, int maxFails, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_UpdateLoginFailed", new { UserId = userId, MaxFails = maxFails }, ct);

    public Task ChangePasswordAsync(int userId, string passwordHash, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_ChangePassword", new { UserId = userId, PasswordHash = passwordHash }, ct);

    public Task UpdateAvatarAsync(int userId, string avatarUrl, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_UpdateUserAvatar", new { UserId = userId, AvatarUrl = avatarUrl }, ct);

    public Task<IEnumerable<MenuDto>> GetUserMenuPermissionsAsync(int userId, CancellationToken ct = default) =>
        QuerySpAsync<MenuDto>("usp_GetUserMenuPermissions", new { UserId = userId }, ct);
}

// Extend UserDto for TotalCount from SQL
public partial class UserDtoDb : UserDto { public int TotalCount { get; set; } }

// ============================================================
// TokenRepository
// ============================================================
public class TokenRepository : BaseRepository, ITokenRepository
{
    public TokenRepository(IDbConnectionFactory factory, ILogger<TokenRepository> logger)
        : base(factory, logger) { }

    public Task SaveRefreshTokenAsync(int userId, string token, DateTime expiresAt, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_SaveRefreshToken", new { UserId = userId, Token = token, ExpiresAt = expiresAt }, ct);

    public async Task<(int UserId, string RoleName, string FullName, string Email, bool IsRevoked, DateTime ExpiresAt)?> GetRefreshTokenAsync(string token, CancellationToken ct = default)
    {
        var row = await QuerySingleSpAsync<dynamic>("usp_GetRefreshToken", new { Token = token }, ct);
        if (row == null) return null;
        return ((int)row.UserId, (string)row.RoleName, (string)row.FullName,
                (string)row.Email, (bool)row.IsRevoked, (DateTime)row.ExpiresAt);
    }

    public Task RevokeAsync(string token, string? replacedBy = null, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_RevokeRefreshToken", new { Token = token, ReplacedBy = replacedBy }, ct);
}

// ============================================================
// ProductRepository
// ============================================================
public class ProductRepository : BaseRepository, IProductRepository
{
    public ProductRepository(IDbConnectionFactory factory, ILogger<ProductRepository> logger)
        : base(factory, logger) { }

    public async Task<(IEnumerable<ProductDto> Items, int TotalCount)> GetAllAsync(
        int? categoryId, string? search, bool? isActive, bool lowStock,
        int page, int pageSize, string sortBy, bool sortDesc, CancellationToken ct = default)
    {
        var items = await QuerySpAsync<ProductDto>("usp_GetProducts",
            new { CategoryId = categoryId, Search = search, IsActive = isActive,
                  LowStock = lowStock, Page = page, PageSize = pageSize,
                  SortBy = sortBy, SortDesc = sortDesc }, ct);
        var list = items.ToList();
        return (list, list.FirstOrDefault()?.TotalCount ?? 0);
    }

    public async Task<ProductDto?> GetByIdAsync(int productId, CancellationToken ct = default)
    {
        using var multi = await QueryMultipleSpAsync("usp_GetProductById", new { ProductId = productId }, ct);
        var product = await multi.ReadFirstOrDefaultAsync<ProductDto>();
        if (product != null)
            product.Images = (await multi.ReadAsync<ProductImageDto>()).ToList();
        return product;
    }

    public Task<ProductDto?> GetByBarcodeAsync(string barcode, CancellationToken ct = default) =>
        QuerySingleSpAsync<ProductDto>("usp_GetProductByBarcode", new { Barcode = barcode }, ct);

    public async Task<int> CreateAsync(CreateProductRequest req, int? createdBy, CancellationToken ct = default)
    {
        string slug = req.Name.ToLower().Replace(" ", "-");
        var result = await QuerySingleSpAsync<dynamic>("usp_CreateProduct",
            new { req.CategoryId, req.UnitId, req.Name, Slug = slug, req.SKU, req.Barcode,
                  req.Description, req.CostPrice, req.SellingPrice, req.MRP, req.StockQuantity,
                  req.LowStockThreshold, req.ReorderLevel, req.TaxPercent, req.Weight,
                  req.IsFeatured, CreatedBy = createdBy }, ct);
        return (int)(result?.ProductId ?? 0);
    }

    public Task UpdateAsync(int productId, UpdateProductRequest req, int? updatedBy, CancellationToken ct = default)
    {
        string slug = req.Name.ToLower().Replace(" ", "-");
        return ExecuteSpAsync("usp_UpdateProduct",
            new { ProductId = productId, req.CategoryId, req.UnitId, req.Name, Slug = slug,
                  req.SKU, req.Barcode, req.Description, req.CostPrice, req.SellingPrice, req.MRP,
                  req.LowStockThreshold, req.ReorderLevel, req.TaxPercent, req.Weight,
                  req.IsFeatured, req.IsActive, UpdatedBy = updatedBy }, ct);
    }

    public Task AdjustStockAsync(int productId, decimal quantity, string movType, string? reference, string? notes, int? movedBy, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_AdjustStock",
            new { ProductId = productId, Quantity = quantity, MovType = movType,
                  Reference = reference, Notes = notes, MovedBy = movedBy }, ct);

    public Task<IEnumerable<ProductDto>> GetLowStockAsync(CancellationToken ct = default) =>
        QuerySpAsync<ProductDto>("usp_GetLowStockProducts", null, ct);

    public Task<IEnumerable<ReorderSuggestionDto>> GetReorderSuggestionsAsync(CancellationToken ct = default) =>
        QuerySpAsync<ReorderSuggestionDto>("usp_GetReorderSuggestions", null, ct);

    public async Task<int> AddImageAsync(int productId, string imageUrl, bool isPrimary, int sortOrder, CancellationToken ct = default)
    {
        var result = await QuerySingleSpAsync<dynamic>("usp_AddProductImage",
            new { ProductId = productId, ImageUrl = imageUrl, IsPrimary = isPrimary, SortOrder = sortOrder }, ct);
        return (int)(result?.ImageId ?? 0);
    }

    public Task DeleteImageAsync(int imageId, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_DeleteProductImage", new { ImageId = imageId }, ct);
}

public partial class ProductDtoDb : ProductDto { public int TotalCount { get; set; } }
    
// ============================================================
// CategoryRepository
// ============================================================
public class CategoryRepository : BaseRepository, ICategoryRepository
{
    public CategoryRepository(IDbConnectionFactory factory, ILogger<CategoryRepository> logger)
        : base(factory, logger) { }

    public Task<IEnumerable<CategoryDto>> GetAllAsync(bool includeInactive, CancellationToken ct = default) =>
        QuerySpAsync<CategoryDto>("usp_GetAllCategories", new { IncludeInactive = includeInactive }, ct);

    public Task<CategoryDto?> GetByIdAsync(int categoryId, CancellationToken ct = default) =>
        QuerySingleSpAsync<CategoryDto>("usp_GetCategoryById", new { CategoryId = categoryId }, ct);

    public async Task<int> CreateAsync(CreateCategoryRequest req, int? createdBy, CancellationToken ct = default)
    {
        string slug = req.Name.ToLower().Replace(" ", "-");
        var result = await QuerySingleSpAsync<dynamic>("usp_CreateCategory",
            new { req.ParentId, req.Name, Slug = slug, req.Description,
                  req.ImageUrl, req.DisplayOrder, CreatedBy = createdBy }, ct);
        return (int)(result?.CategoryId ?? 0);
    }

    public Task UpdateAsync(int categoryId, UpdateCategoryRequest req, int? updatedBy, CancellationToken ct = default)
    {
        string slug = req.Name.ToLower().Replace(" ", "-");
        return ExecuteSpAsync("usp_UpdateCategory",
            new { CategoryId = categoryId, req.ParentId, req.Name, Slug = slug,
                  req.Description, req.ImageUrl, req.DisplayOrder, req.IsActive,
                  UpdatedBy = updatedBy }, ct);
    }

    public Task DeleteAsync(int categoryId, int? deletedBy, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_DeleteCategory", new { CategoryId = categoryId, DeletedBy = deletedBy }, ct);
}

// ============================================================
// OrderRepository
// ============================================================
public class OrderRepository : BaseRepository, IOrderRepository
{
    public OrderRepository(IDbConnectionFactory factory, ILogger<OrderRepository> logger)
        : base(factory, logger) { }

    public async Task<(IEnumerable<OrderDto> Items, int TotalCount)> GetAllAsync(
        int? customerId, string? status, DateTime? startDate, DateTime? endDate,
        string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var items = await QuerySpAsync<OrderDto>("usp_GetOrders",
            new { CustomerId = customerId, Status = status, StartDate = startDate,
                  EndDate = endDate, Search = search, Page = page, PageSize = pageSize }, ct);
        var list = items.ToList();
        return (list, list.FirstOrDefault()?.TotalCount ?? 0);
    }

    public async Task<OrderDto?> GetByIdAsync(int orderId, CancellationToken ct = default)
    {
        using var multi = await QueryMultipleSpAsync("usp_GetOrderById", new { OrderId = orderId }, ct);
        var order = await multi.ReadFirstOrDefaultAsync<OrderDto>();
        if (order != null)
        {
            order.Items = (await multi.ReadAsync<OrderItemDto>()).ToList();
            order.StatusHistory = (await multi.ReadAsync<OrderStatusHistoryDto>()).ToList();
        }
        return order;
    }

    public async Task<(int OrderId, string OrderNumber, decimal Total)> CreateAsync(
        CreateOrderRequest req, int? createdBy, CancellationToken ct = default)
    {
        string itemsJson = JsonSerializer.Serialize(req.Items);
        var result = await QuerySingleSpAsync<dynamic>("usp_CreateOrder",
            new { req.CustomerId, req.AddressId, CouponCode = req.CouponCode,
                  req.PaymentMethod, req.Notes, CreatedBy = createdBy,
                  ItemsJson = itemsJson }, ct);
        return ((int)result!.OrderId, (string)result.OrderNumber, (decimal)result.TotalAmount);
    }

    public Task UpdateStatusAsync(int orderId, string newStatus, string? note, int? changedBy, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_UpdateOrderStatus",
            new { OrderId = orderId, NewStatus = newStatus, Note = note, ChangedBy = changedBy }, ct);

    public Task AssignDeliveryStaffAsync(int orderId, int staffId, int? assignedBy, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_AssignDeliveryStaff",
            new { OrderId = orderId, StaffId = staffId, AssignedBy = assignedBy }, ct);

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        using var multi = await QueryMultipleSpAsync("usp_GetDashboardStats", null, ct);
        var stats = await multi.ReadFirstAsync<DashboardStatsDto>();
        stats.DailyRevenue = (await multi.ReadAsync<DailyRevenueDto>()).ToList();
        var recentRaw = (await multi.ReadAsync<dynamic>()).ToList();
        stats.RecentOrders = recentRaw.Select(r => new OrderDto
        {
            OrderId = r.OrderId, OrderNumber = r.OrderNumber,
            Status = r.Status, TotalAmount = r.TotalAmount,
            CreatedAt = r.CreatedAt, CustomerName = r.CustomerName
        }).ToList();
        return stats;
    }

    public Task<IEnumerable<ActivityHeatmapDto>> GetActivityHeatmapAsync(CancellationToken ct = default) =>
        QuerySpAsync<ActivityHeatmapDto>("usp_GetActivityHeatmap", null, ct);
}

public partial class OrderDtoDb : OrderDto  { public int TotalCount { get; set; } }

// ============================================================
// CouponRepository
// ============================================================
public class CouponRepository : BaseRepository, ICouponRepository
{
    public CouponRepository(IDbConnectionFactory factory, ILogger<CouponRepository> logger)
        : base(factory, logger) { }

    public Task<IEnumerable<CouponDto>> GetAllAsync(bool? isActive, CancellationToken ct = default) =>
        QuerySpAsync<CouponDto>("usp_GetCoupons", new { IsActive = isActive }, ct);

    public async Task<int> CreateAsync(CreateCouponRequest req, int? createdBy, CancellationToken ct = default)
    {
        var result = await QuerySingleSpAsync<dynamic>("usp_CreateCoupon",
            new { req.Code, req.Description, req.CouponType, req.DiscountValue,
                  req.MinOrderAmount, req.MaxDiscount, req.UsageLimitTotal, req.UsageLimitUser,
                  req.StartDate, req.EndDate, CreatedBy = createdBy }, ct);
        return (int)(result?.CouponId ?? 0);
    }

    public Task ToggleAsync(int couponId, bool isActive, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_ToggleCoupon", new { CouponId = couponId, IsActive = isActive }, ct);

    public Task<CouponValidationResult> ValidateAsync(string code, decimal orderAmount, int? userId, CancellationToken ct = default) =>
        QuerySingleSpAsync<CouponValidationResult>("usp_ValidateCoupon",
            new { Code = code, OrderAmount = orderAmount, UserId = userId }, ct)!;
}

// ============================================================
// ReportRepository
// ============================================================
public class ReportRepository : BaseRepository, IReportRepository
{
    public ReportRepository(IDbConnectionFactory factory, ILogger<ReportRepository> logger)
        : base(factory, logger) { }

    public async Task<SalesReportDto> GetSalesReportAsync(DateTime startDate, DateTime endDate, int? categoryId, int? staffId, CancellationToken ct = default)
    {
        using var multi = await QueryMultipleSpAsync("usp_GetSalesReport",
            new { StartDate = startDate, EndDate = endDate, CategoryId = categoryId, StaffId = staffId }, ct);
        var summary = await multi.ReadFirstAsync<SalesReportDto>();
        summary.DailyBreakdown = (await multi.ReadAsync<DailyRevenueDto>()).ToList();
        summary.TopProducts = (await multi.ReadAsync<TopProductDto>()).ToList();
        return summary;
    }

    public Task<IEnumerable<InventoryValuationDto>> GetInventoryValuationAsync(int? categoryId, CancellationToken ct = default) =>
        QuerySpAsync<InventoryValuationDto>("usp_GetInventoryValuationReport",
            new { CategoryId = categoryId }, ct);

    public Task<IEnumerable<StaffPerformanceDto>> GetStaffPerformanceAsync(DateTime startDate, DateTime endDate, CancellationToken ct = default) =>
        QuerySpAsync<StaffPerformanceDto>("usp_GetStaffPerformanceReport",
            new { StartDate = startDate, EndDate = endDate }, ct);
}

// ============================================================
// FeedbackRepository
// ============================================================
public class FeedbackRepository : BaseRepository, IFeedbackRepository
{
    public FeedbackRepository(IDbConnectionFactory factory, ILogger<FeedbackRepository> logger)
        : base(factory, logger) { }

    public async Task<(IEnumerable<ReviewDto> Items, int TotalCount)> GetReviewsAsync(
        int productId, bool? isApproved, int page, int pageSize, CancellationToken ct = default)
    {
        var items = await QuerySpAsync<ReviewDto>("usp_GetProductReviews",
            new { ProductId = productId, IsApproved = isApproved, Page = page, PageSize = pageSize }, ct);
        var list = items.ToList();
        return (list, list.FirstOrDefault()?.TotalCount ?? 0);
    }

    public async Task<(IEnumerable<ReviewDto> Items, int TotalCount)> GetPendingReviewsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var items = await QuerySpAsync<ReviewDto>("usp_GetPendingReviews",
            new { Page = page, PageSize = pageSize }, ct);
        var list = items.ToList();
        return (list, list.FirstOrDefault()?.TotalCount ?? 0);
    }

    public async Task<int> CreateReviewAsync(int productId, int customerId, int rating, string? title, string? body, CancellationToken ct = default)
    {
        var result = await QuerySingleSpAsync<dynamic>("usp_CreateReview",
            new { ProductId = productId, CustomerId = customerId, Rating = rating, Title = title, Body = body }, ct);
        return (int)(result?.ReviewId ?? 0);
    }

    public Task ModerateReviewAsync(int reviewId, bool isApproved, bool isHidden, int? moderatedBy, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_ModerateReview",
            new { ReviewId = reviewId, IsApproved = isApproved, IsHidden = isHidden, ModBy = moderatedBy }, ct);
}

public partial class ReviewDtoDb : ReviewDto { public int TotalCount { get; set; } }

// ============================================================
// NotificationRepository
// ============================================================
public class NotificationRepository : BaseRepository, INotificationRepository
{
    public NotificationRepository(IDbConnectionFactory factory, ILogger<NotificationRepository> logger)
        : base(factory, logger) { }

    public async Task<(IEnumerable<NotificationDto> Items, int TotalCount)> GetAsync(
        int userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default)
    {
        var items = await QuerySpAsync<NotificationDto>("usp_GetUserNotifications",
            new { UserId = userId, UnreadOnly = unreadOnly, Page = page, PageSize = pageSize }, ct);
        var list = items.ToList();
        return (list, list.FirstOrDefault()?.TotalCount ?? 0);
    }

    public async Task<int> CreateAsync(int userId, string title, string message, string type, string? actionUrl, CancellationToken ct = default)
    {
        var result = await QuerySingleSpAsync<dynamic>("usp_CreateNotification",
            new { UserId = userId, Title = title, Message = message, Type = type, ActionUrl = actionUrl }, ct);
        return (int)(result?.NotificationId ?? 0);
    }

    public Task MarkReadAsync(int userId, int? notificationId, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_MarkNotificationsRead",
            new { UserId = userId, NotificationId = notificationId }, ct);
}

public partial class NotificationDtoDb : NotificationDto { public int TotalCount { get; set; } }

// ============================================================
// MenuRepository
// ============================================================
public class MenuRepository : BaseRepository, IMenuRepository
{
    public MenuRepository(IDbConnectionFactory factory, ILogger<MenuRepository> logger)
        : base(factory, logger) { }

    public Task<IEnumerable<MenuDto>> GetAllMenusAsync(CancellationToken ct = default) =>
        QuerySpAsync<MenuDto>("usp_GetAllMenus", null, ct);

    public Task<IEnumerable<MenuDto>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default) =>
        QuerySpAsync<MenuDto>("usp_GetRolePermissions", new { RoleId = roleId }, ct);

    public Task SavePermissionAsync(int roleId, int menuId, bool canView, bool canAdd, bool canEdit, bool canDelete, int? updatedBy, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_SaveRoleMenuPermissions",
            new { RoleId = roleId, MenuId = menuId, CanView = canView, CanAdd = canAdd,
                  CanEdit = canEdit, CanDelete = canDelete, UpdatedBy = updatedBy }, ct);
}

// ============================================================
// SettingsRepository
// ============================================================
public class SettingsRepository : BaseRepository, ISettingsRepository
{
    public SettingsRepository(IDbConnectionFactory factory, ILogger<SettingsRepository> logger)
        : base(factory, logger) { }

    public Task<IEnumerable<SettingDto>> GetAllAsync(string? category, CancellationToken ct = default) =>
        QuerySpAsync<SettingDto>("usp_GetSettings", new { Category = category }, ct);

    public Task UpdateAsync(string key, string? value, int? updatedBy, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_UpdateSetting",
            new { SettingKey = key, SettingValue = value, UpdatedBy = updatedBy }, ct);
}

// ============================================================
// AuditRepository
// ============================================================
public class AuditRepository : BaseRepository, IAuditRepository
{
    public AuditRepository(IDbConnectionFactory factory, ILogger<AuditRepository> logger)
        : base(factory, logger) { }

    public async Task<(IEnumerable<AuditLogDto> Items, int TotalCount)> GetAsync(
        string? tableName, string? recordId, DateTime? startDate, DateTime? endDate,
        int page, int pageSize, CancellationToken ct = default)
    {
        var items = await QuerySpAsync<AuditLogDto>("usp_GetAuditLogs",
            new { TableName = tableName, RecordId = recordId, StartDate = startDate,
                  EndDate = endDate, Page = page, PageSize = pageSize }, ct);
        var list = items.ToList();
        return (list, list.FirstOrDefault()?.TotalCount ?? 0);
    }

    public Task WriteAsync(string tableName, string recordId, string action, string? oldValues, string? newValues, int? changedBy, string? ipAddress, CancellationToken ct = default) =>
        ExecuteSpAsync("usp_WriteAuditLog",
            new { TableName = tableName, RecordId = recordId, Action = action,
                  OldValues = oldValues, NewValues = newValues,
                  ChangedBy = changedBy, IPAddress = ipAddress }, ct);
}

public partial class AuditLogDtoDb : AuditLogDto { public int TotalCount { get; set; } }

using GroceryShop.Application.DTOs;

namespace GroceryShop.Application.Interfaces;

/// <summary>Data access for User entities via stored procedures.</summary>
public interface IUserRepository
{
    Task<UserDto?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<UserDto?> GetByIdAsync(int userId, CancellationToken ct = default);
    Task<(IEnumerable<UserDto> Items, int TotalCount)> GetAllAsync(int? roleId, bool? isActive, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<int> CreateAsync(string fullName, string email, string? phone, string passwordHash, int roleId, int? createdBy, CancellationToken ct = default);
    Task UpdateAsync(int userId, string fullName, string? phone, int roleId, bool isActive, int? updatedBy, CancellationToken ct = default);
    Task DeleteAsync(int userId, int? deletedBy, CancellationToken ct = default);
    Task UpdateLoginSuccessAsync(int userId, CancellationToken ct = default);
    Task UpdateLoginFailedAsync(int userId, int maxFails, CancellationToken ct = default);
    Task ChangePasswordAsync(int userId, string passwordHash, CancellationToken ct = default);
    Task UpdateAvatarAsync(int userId, string avatarUrl, CancellationToken ct = default);
    Task<IEnumerable<MenuDto>> GetUserMenuPermissionsAsync(int userId, CancellationToken ct = default);
}

/// <summary>Data access for refresh token management.</summary>
public interface ITokenRepository
{
    Task SaveRefreshTokenAsync(int userId, string token, DateTime expiresAt, CancellationToken ct = default);
    Task<(int UserId, string RoleName, string FullName, string Email, bool IsRevoked, DateTime ExpiresAt)?> GetRefreshTokenAsync(string token, CancellationToken ct = default);
    Task RevokeAsync(string token, string? replacedBy = null, CancellationToken ct = default);
}

/// <summary>Data access for Product entities.</summary>
public interface IProductRepository
{
    Task<(IEnumerable<ProductDto> Items, int TotalCount)> GetAllAsync(int? categoryId, string? search, bool? isActive, bool lowStock, int page, int pageSize, string sortBy, bool sortDesc, CancellationToken ct = default);
    Task<ProductDto?> GetByIdAsync(int productId, CancellationToken ct = default);
    Task<ProductDto?> GetByBarcodeAsync(string barcode, CancellationToken ct = default);
    Task<int> CreateAsync(CreateProductRequest req, int? createdBy, CancellationToken ct = default);
    Task UpdateAsync(int productId, UpdateProductRequest req, int? updatedBy, CancellationToken ct = default);
    Task AdjustStockAsync(int productId, decimal quantity, string movType, string? reference, string? notes, int? movedBy, CancellationToken ct = default);
    Task<IEnumerable<ProductDto>> GetLowStockAsync(CancellationToken ct = default);
    Task<IEnumerable<ReorderSuggestionDto>> GetReorderSuggestionsAsync(CancellationToken ct = default);
    Task<int> AddImageAsync(int productId, string imageUrl, bool isPrimary, int sortOrder, CancellationToken ct = default);
    Task DeleteImageAsync(int imageId, CancellationToken ct = default);
}

/// <summary>Data access for Category entities.</summary>
public interface ICategoryRepository
{
    Task<IEnumerable<CategoryDto>> GetAllAsync(bool includeInactive, CancellationToken ct = default);
    Task<CategoryDto?> GetByIdAsync(int categoryId, CancellationToken ct = default);
    Task<int> CreateAsync(CreateCategoryRequest req, int? createdBy, CancellationToken ct = default);
    Task UpdateAsync(int categoryId, UpdateCategoryRequest req, int? updatedBy, CancellationToken ct = default);
    Task DeleteAsync(int categoryId, int? deletedBy, CancellationToken ct = default);
}

/// <summary>Data access for Order lifecycle.</summary>
public interface IOrderRepository
{
    Task<(IEnumerable<OrderDto> Items, int TotalCount)> GetAllAsync(int? customerId, string? status, DateTime? startDate, DateTime? endDate, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<OrderDto?> GetByIdAsync(int orderId, CancellationToken ct = default);
    Task<(int OrderId, string OrderNumber, decimal Total)> CreateAsync(CreateOrderRequest req, int? createdBy, CancellationToken ct = default);
    Task UpdateStatusAsync(int orderId, string newStatus, string? note, int? changedBy, CancellationToken ct = default);
    Task AssignDeliveryStaffAsync(int orderId, int staffId, int? assignedBy, CancellationToken ct = default);
    Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken ct = default);
    Task<IEnumerable<ActivityHeatmapDto>> GetActivityHeatmapAsync(CancellationToken ct = default);
}

/// <summary>Data access for Coupons.</summary>
public interface ICouponRepository
{
    Task<IEnumerable<CouponDto>> GetAllAsync(bool? isActive, CancellationToken ct = default);
    Task<int> CreateAsync(CreateCouponRequest req, int? createdBy, CancellationToken ct = default);
    Task ToggleAsync(int couponId, bool isActive, CancellationToken ct = default);
    Task<CouponValidationResult> ValidateAsync(string code, decimal orderAmount, int? userId, CancellationToken ct = default);
}

/// <summary>Data access for Reports.</summary>
public interface IReportRepository
{
    Task<SalesReportDto> GetSalesReportAsync(DateTime startDate, DateTime endDate, int? categoryId, int? staffId, CancellationToken ct = default);
    Task<IEnumerable<InventoryValuationDto>> GetInventoryValuationAsync(int? categoryId, CancellationToken ct = default);
    Task<IEnumerable<StaffPerformanceDto>> GetStaffPerformanceAsync(DateTime startDate, DateTime endDate, CancellationToken ct = default);
}

/// <summary>Data access for Feedback and Reviews.</summary>
public interface IFeedbackRepository
{
    Task<(IEnumerable<ReviewDto> Items, int TotalCount)> GetReviewsAsync(int productId, bool? isApproved, int page, int pageSize, CancellationToken ct = default);
    Task<(IEnumerable<ReviewDto> Items, int TotalCount)> GetPendingReviewsAsync(int page, int pageSize, CancellationToken ct = default);
    Task<int> CreateReviewAsync(int productId, int customerId, int rating, string? title, string? body, CancellationToken ct = default);
    Task ModerateReviewAsync(int reviewId, bool isApproved, bool isHidden, int? moderatedBy, CancellationToken ct = default);
}

/// <summary>Data access for Notifications.</summary>
public interface INotificationRepository
{
    Task<(IEnumerable<NotificationDto> Items, int TotalCount)> GetAsync(int userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default);
    Task<int> CreateAsync(int userId, string title, string message, string type, string? actionUrl, CancellationToken ct = default);
    Task MarkReadAsync(int userId, int? notificationId, CancellationToken ct = default);
}

/// <summary>Data access for dynamic menus and permissions.</summary>
public interface IMenuRepository
{
    Task<IEnumerable<MenuDto>> GetAllMenusAsync(CancellationToken ct = default);
    Task<IEnumerable<MenuDto>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default);
    Task SavePermissionAsync(int roleId, int menuId, bool canView, bool canAdd, bool canEdit, bool canDelete, int? updatedBy, CancellationToken ct = default);
}

/// <summary>Data access for Store Settings.</summary>
public interface ISettingsRepository
{
    Task<IEnumerable<SettingDto>> GetAllAsync(string? category, CancellationToken ct = default);
    Task UpdateAsync(string key, string? value, int? updatedBy, CancellationToken ct = default);
}

/// <summary>Data access for Audit Logs.</summary>
public interface IAuditRepository
{
    Task<(IEnumerable<AuditLogDto> Items, int TotalCount)> GetAsync(string? tableName, string? recordId, DateTime? startDate, DateTime? endDate, int page, int pageSize, CancellationToken ct = default);
    Task WriteAsync(string tableName, string recordId, string action, string? oldValues, string? newValues, int? changedBy, string? ipAddress, CancellationToken ct = default);
}

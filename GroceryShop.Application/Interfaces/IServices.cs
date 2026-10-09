using GroceryShop.Application.Common;
using GroceryShop.Application.DTOs;

namespace GroceryShop.Application.Interfaces;

/// <summary>Authentication and token management operations.</summary>
public interface IAuthService
{
    /// <summary>Authenticate user credentials and issue JWT + refresh token.</summary>
    Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct = default);

    /// <summary>Issue new access token using a valid refresh token.</summary>
    Task<ApiResponse<LoginResponse>> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken ct = default);

    /// <summary>Revoke refresh token on logout.</summary>
    Task<ApiResponse<bool>> LogoutAsync(string refreshToken, CancellationToken ct = default);

    /// <summary>Change the authenticated user's password.</summary>
    Task<ApiResponse<bool>> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default);
}

/// <summary>User and staff management operations.</summary>
public interface IUserService
{
    Task<ApiResponse<PagedResult<UserDto>>> GetUsersAsync(int? roleId, bool? isActive, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<ApiResponse<UserDto>> GetUserByIdAsync(int userId, CancellationToken ct = default);
    Task<ApiResponse<int>> CreateUserAsync(CreateUserRequest request, int createdBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> UpdateUserAsync(int userId, UpdateUserRequest request, int updatedBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> DeleteUserAsync(int userId, int deletedBy, CancellationToken ct = default);
    Task<ApiResponse<string>> UpdateAvatarAsync(int userId, string avatarUrl, CancellationToken ct = default);
}

/// <summary>Product catalog operations.</summary>
public interface IProductService
{
    Task<ApiResponse<PagedResult<ProductDto>>> GetProductsAsync(int? categoryId, string? search, bool? isActive, bool lowStock, int page, int pageSize, string sortBy, bool sortDesc, CancellationToken ct = default);
    Task<ApiResponse<ProductDto>> GetProductByIdAsync(int productId, CancellationToken ct = default);
    Task<ApiResponse<ProductDto>> GetProductByBarcodeAsync(string barcode, CancellationToken ct = default);
    Task<ApiResponse<int>> CreateProductAsync(CreateProductRequest request, int createdBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> UpdateProductAsync(int productId, UpdateProductRequest request, int updatedBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> DeleteProductAsync(int productId, int deletedBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> AdjustStockAsync(int productId, StockAdjustRequest request, int movedBy, CancellationToken ct = default);
    Task<ApiResponse<IEnumerable<ProductDto>>> GetLowStockProductsAsync(CancellationToken ct = default);
    Task<ApiResponse<IEnumerable<ReorderSuggestionDto>>> GetReorderSuggestionsAsync(CancellationToken ct = default);
    Task<ApiResponse<int>> AddProductImageAsync(int productId, string imageUrl, bool isPrimary, int sortOrder, CancellationToken ct = default);
    Task<ApiResponse<bool>> DeleteProductImageAsync(int imageId, CancellationToken ct = default);
    Task<ApiResponse<bool>> BulkImportProductsAsync(Stream excelStream, int createdBy, CancellationToken ct = default);
}

/// <summary>Category management operations.</summary>
public interface ICategoryService
{
    Task<ApiResponse<IEnumerable<CategoryDto>>> GetCategoriesAsync(bool includeInactive, CancellationToken ct = default);
    Task<ApiResponse<CategoryDto>> GetCategoryByIdAsync(int categoryId, CancellationToken ct = default);
    Task<ApiResponse<int>> CreateCategoryAsync(CreateCategoryRequest request, int createdBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> UpdateCategoryAsync(int categoryId, UpdateCategoryRequest request, int updatedBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> DeleteCategoryAsync(int categoryId, int deletedBy, CancellationToken ct = default);
}

/// <summary>Order lifecycle management.</summary>
public interface IOrderService
{
    Task<ApiResponse<PagedResult<OrderDto>>> GetOrdersAsync(int? customerId, string? status, DateTime? startDate, DateTime? endDate, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<ApiResponse<OrderDto>> GetOrderByIdAsync(int orderId, CancellationToken ct = default);
    Task<ApiResponse<(int OrderId, string OrderNumber, decimal Total)>> CreateOrderAsync(CreateOrderRequest request, int createdBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequest request, int changedBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> AssignDeliveryStaffAsync(int orderId, AssignDeliveryRequest request, int assignedBy, CancellationToken ct = default);
    Task<ApiResponse<DashboardStatsDto>> GetDashboardStatsAsync(CancellationToken ct = default);
    Task<ApiResponse<IEnumerable<ActivityHeatmapDto>>> GetActivityHeatmapAsync(CancellationToken ct = default);
}

/// <summary>Coupon and pricing operations.</summary>
public interface ICouponService
{
    Task<ApiResponse<IEnumerable<CouponDto>>> GetCouponsAsync(bool? isActive, CancellationToken ct = default);
    Task<ApiResponse<int>> CreateCouponAsync(CreateCouponRequest request, int createdBy, CancellationToken ct = default);
    Task<ApiResponse<bool>> ToggleCouponAsync(int couponId, bool isActive, CancellationToken ct = default);
    Task<ApiResponse<CouponValidationResult>> ValidateCouponAsync(ValidateCouponRequest request, int? userId, CancellationToken ct = default);
}

/// <summary>Reporting and analytics.</summary>
public interface IReportService
{
    Task<ApiResponse<SalesReportDto>> GetSalesReportAsync(ReportFilterRequest filter, CancellationToken ct = default);
    Task<ApiResponse<IEnumerable<InventoryValuationDto>>> GetInventoryValuationAsync(int? categoryId, CancellationToken ct = default);
    Task<ApiResponse<IEnumerable<StaffPerformanceDto>>> GetStaffPerformanceAsync(ReportFilterRequest filter, CancellationToken ct = default);
    Task<byte[]> ExportSalesReportToExcelAsync(ReportFilterRequest filter, CancellationToken ct = default);
    Task<byte[]> ExportInventoryToExcelAsync(int? categoryId, CancellationToken ct = default);
}

/// <summary>Product review and feedback moderation.</summary>
public interface IFeedbackService
{
    Task<ApiResponse<PagedResult<ReviewDto>>> GetReviewsAsync(int productId, bool? isApproved, int page, int pageSize, CancellationToken ct = default);
    Task<ApiResponse<PagedResult<ReviewDto>>> GetPendingReviewsAsync(int page, int pageSize, CancellationToken ct = default);
    Task<ApiResponse<int>> CreateReviewAsync(CreateReviewRequest request, int customerId, CancellationToken ct = default);
    Task<ApiResponse<bool>> ModerateReviewAsync(int reviewId, ModerateReviewRequest request, int moderatedBy, CancellationToken ct = default);
}

/// <summary>In-app notification management.</summary>
public interface INotificationService
{
    Task<ApiResponse<PagedResult<NotificationDto>>> GetNotificationsAsync(int userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default);
    Task<ApiResponse<bool>> MarkReadAsync(int userId, int? notificationId, CancellationToken ct = default);
    Task SendNotificationAsync(int userId, string title, string message, string type = "Info", string? actionUrl = null, CancellationToken ct = default);
    Task SendBroadcastAsync(IEnumerable<int> userIds, string title, string message, CancellationToken ct = default);
}

/// <summary>Dynamic menu and permission configuration.</summary>
public interface IMenuService
{
    Task<ApiResponse<IEnumerable<MenuDto>>> GetAllMenusAsync(CancellationToken ct = default);
    Task<ApiResponse<IEnumerable<MenuDto>>> GetUserMenusAsync(int userId, CancellationToken ct = default);
    Task<ApiResponse<IEnumerable<MenuDto>>> GetRolePermissionsAsync(int roleId, CancellationToken ct = default);
    Task<ApiResponse<bool>> SavePermissionAsync(SavePermissionRequest request, int updatedBy, CancellationToken ct = default);
}

/// <summary>Store and system settings management.</summary>
public interface ISettingsService
{
    Task<ApiResponse<IEnumerable<SettingDto>>> GetSettingsAsync(string? category, CancellationToken ct = default);
    Task<ApiResponse<bool>> UpdateSettingAsync(UpdateSettingRequest request, int updatedBy, CancellationToken ct = default);
    Task<T?> GetSettingValueAsync<T>(string key, CancellationToken ct = default);
}

/// <summary>Audit trail read access.</summary>
public interface IAuditService
{
    Task<ApiResponse<PagedResult<AuditLogDto>>> GetAuditLogsAsync(string? tableName, string? recordId, DateTime? startDate, DateTime? endDate, int page, int pageSize, CancellationToken ct = default);
}

/// <summary>Email notification dispatching (SMTP-abstracted).</summary>
public interface IEmailService
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
    Task SendOrderConfirmationAsync(string to, string customerName, string orderNumber, decimal total, CancellationToken ct = default);
    Task SendLowStockAlertAsync(string to, IEnumerable<string> productNames, CancellationToken ct = default);
}

/// <summary>File/image storage abstraction.</summary>
public interface IFileStorageService
{
    Task<string> UploadAsync(Stream stream, string fileName, string folder, CancellationToken ct = default);
    Task DeleteAsync(string fileUrl, CancellationToken ct = default);
}

/// <summary>Current user context from JWT claims.</summary>
public interface ICurrentUserService
{
    int UserId { get; }
    string Email { get; }
    string RoleName { get; }
    bool IsAuthenticated { get; }
    string? IPAddress { get; }
}



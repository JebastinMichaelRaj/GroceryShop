namespace GroceryShop.Application.DTOs;

// ============================================================
// AUTH DTOs
// ============================================================

public record LoginRequest(string Email, string Password);

public record LoginResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserDto User
);

public record RefreshTokenRequest(string RefreshToken);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmPassword ,string PasswordHash);

// ============================================================
// USER DTOs
// ============================================================

public class UserDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public int RoleId { get; set; }
    public string RoleName { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string LanguageCode { get; set; } = "en";
    public int TotalCount { get; set; }
    public string PasswordHash { get; set; }
}

public record CreateUserRequest(
    string FullName,
    string Email,
    string? PhoneNumber,
    string Password,
    int RoleId
);

public record UpdateUserRequest(
    string FullName,
    string? PhoneNumber,
    int RoleId,
    bool IsActive
);

// ============================================================
// PRODUCT DTOs
// ============================================================

public class ProductDto
{
    public int ProductId { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public int UnitId { get; set; }
    public string UnitName { get; set; } = "";
    public string UnitSymbol { get; set; } = "";
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string SKU { get; set; } = "";
    public string? Barcode { get; set; }
    public string? Description { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal? MRP { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal LowStockThreshold { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsActive { get; set; }
    public bool IsFeatured { get; set; }
    public decimal TaxPercent { get; set; }
    public decimal? Weight { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? PrimaryImage { get; set; }
    public bool IsLowStock { get; set; }
    public List<ProductImageDto> Images { get; set; } = new();
    public int TotalCount { get; set; }
}

public class ProductImageDto
{
    public int ImageId { get; set; }
    public string ImageUrl { get; set; } = "";
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
}

public record CreateProductRequest(
    int CategoryId,
    int UnitId,
    string Name,
    string SKU,
    string? Barcode,
    string? Description,
    decimal CostPrice,
    decimal SellingPrice,
    decimal? MRP,
    decimal StockQuantity,
    decimal LowStockThreshold,
    decimal ReorderLevel,
    decimal TaxPercent,
    decimal? Weight,
    bool IsFeatured
);

public record UpdateProductRequest(
    int CategoryId,
    int UnitId,
    string Name,
    string SKU,
    string? Barcode,
    string? Description,
    decimal CostPrice,
    decimal SellingPrice,
    decimal? MRP,
    decimal LowStockThreshold,
    decimal ReorderLevel,
    decimal TaxPercent,
    decimal? Weight,
    bool IsFeatured,
    bool IsActive
);

public record StockAdjustRequest(
    decimal Quantity,
    string MovementType,
    string? Reference,
    string? Notes
);

// ============================================================
// CATEGORY DTOs
// ============================================================

public class CategoryDto
{
    public int CategoryId { get; set; }
    public int? ParentId { get; set; }
    public string? ParentName { get; set; }
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int ProductCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public record CreateCategoryRequest(
    int? ParentId,
    string Name,
    string? Description,
    string? ImageUrl,
    int DisplayOrder
);

public record UpdateCategoryRequest(
    int? ParentId,
    string Name,
    string? Description,
    string? ImageUrl,
    int DisplayOrder,
    bool IsActive
);

// ============================================================
// ORDER DTOs
// ============================================================

public class OrderDto
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = "";
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public string Status { get; set; } = "";
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? PaymentMethod { get; set; }
    public string PaymentStatus { get; set; } = "";
    public string? Notes { get; set; }
    public string? CouponCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? ExpectedDelivery { get; set; }
    public string? AssignedStaffName { get; set; }
    public int ItemCount { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public List<OrderStatusHistoryDto> StatusHistory { get; set; } = new();
    // Address
    public string? AddressLine1 { get; set; }
    public string? AddressCity { get; set; }
    public string? AddressState { get; set; }
    public int TotalCount { get; set; }
}

public class OrderItemDto
{
    public int OrderItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string SKU { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPct { get; set; }
    public decimal TaxPct { get; set; }
    public decimal LineTotal { get; set; }
    public string UnitSymbol { get; set; } = "";
    public string? ImageUrl { get; set; }
}

public class OrderStatusHistoryDto
{
    public int HistoryId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = "";
    public string? Note { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? ChangedByName { get; set; }
}

public class CreateOrderRequest
{
    public int CustomerId { get; set; }
    public int? AddressId { get; set; }
    public string? CouponCode { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Notes { get; set; }
    public List<OrderItemRequest> Items { get; set; } = new();
}

public record OrderItemRequest(int ProductId, decimal Quantity, decimal UnitPrice);

public record UpdateOrderStatusRequest(string NewStatus, string? Note);

public record AssignDeliveryRequest(int StaffId);

// ============================================================
// COUPON DTOs
// ============================================================

public class CouponDto
{
    public int CouponId { get; set; }
    public string Code { get; set; } = "";
    public string? Description { get; set; }
    public string CouponType { get; set; } = "";
    public decimal DiscountValue { get; set; }
    public decimal MinOrderAmount { get; set; }
    public decimal? MaxDiscount { get; set; }
    public int? UsageLimitTotal { get; set; }
    public int? UsageLimitUser { get; set; }
    public int UsedCount { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
    public bool IsExpired { get; set; }
}

public record CreateCouponRequest(
    string Code,
    string? Description,
    string CouponType,
    decimal DiscountValue,
    decimal MinOrderAmount,
    decimal? MaxDiscount,
    int? UsageLimitTotal,
    int? UsageLimitUser,
    DateTime StartDate,
    DateTime EndDate
);

public record ValidateCouponRequest(string Code, decimal OrderAmount);

public class CouponValidationResult
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = "";
    public int? CouponId { get; set; }
    public string? CouponType { get; set; }
    public decimal DiscountAmount { get; set; }
    public bool FreeDelivery { get; set; }
}

// ============================================================
// DASHBOARD DTOs
// ============================================================

public class DashboardStatsDto
{
    public int TodayOrders { get; set; }
    public decimal TodayRevenue { get; set; }
    public int PendingOrders { get; set; }
    public int LowStockCount { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public decimal MonthRevenue { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<DailyRevenueDto> DailyRevenue { get; set; } = new();
    public List<OrderDto> RecentOrders { get; set; } = new();
}

public class DailyRevenueDto
{
    public DateTime Date { get; set; }
    public decimal Revenue { get; set; }
    public int OrderCount { get; set; }
}

public class ActivityHeatmapDto
{
    public DateTime Date { get; set; }
    public int OrderCount { get; set; }
}

public class ReorderSuggestionDto
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string SKU { get; set; } = "";
    public decimal CurrentStock { get; set; }
    public decimal AvgDailySales { get; set; }
    public int DaysOfStockLeft { get; set; }
    public decimal SuggestedReorderQty { get; set; }
}

// ============================================================
// REPORT DTOs
// ============================================================

public class SalesReportDto
{
    public int TotalOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalDiscounts { get; set; }
    public decimal AvgOrderValue { get; set; }
    public int DeliveredOrders { get; set; }
    public int CancelledOrders { get; set; }
    public List<DailyRevenueDto> DailyBreakdown { get; set; } = new();
    public List<TopProductDto> TopProducts { get; set; } = new();
}

public class TopProductDto
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string SKU { get; set; } = "";
    public decimal TotalQtySold { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class InventoryValuationDto
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public string SKU { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public decimal StockQuantity { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal CostValue { get; set; }
    public decimal RetailValue { get; set; }
    public decimal PotentialProfit { get; set; }
    public string StockStatus { get; set; } = "";
}

public class StaffPerformanceDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string EmployeeCode { get; set; } = "";
    public int TotalDeliveries { get; set; }
    public decimal TotalDeliveryValue { get; set; }
    public int? AvgDeliveryHours { get; set; }
    public int Completed { get; set; }
    public int Cancelled { get; set; }
}

public record ReportFilterRequest(
    DateTime StartDate,
    DateTime EndDate,
    int? CategoryId = null,
    int? StaffId = null
);

// ============================================================
// NOTIFICATION DTOs
// ============================================================

public class NotificationDto
{
    public int NotificationId { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string Type { get; set; } = "";
    public bool IsRead { get; set; }
    public string? ActionUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public int UnreadCount { get; set; }
    public int TotalCount { get; set; }
}

// ============================================================
// MENU & PERMISSION DTOs
// ============================================================

public class MenuDto
{
    public int MenuId { get; set; }
    public int? ParentMenuId { get; set; }
    public string? ParentTitle { get; set; }
    public string Title { get; set; } = "";
    public string? Icon { get; set; }
    public string? Url { get; set; }
    public string? Controller { get; set; }
    public string? Action { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public bool CanView { get; set; }
    public bool CanAdd { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public List<MenuDto> Children { get; set; } = new();
}

public record SavePermissionRequest(
    int RoleId,
    int MenuId,
    bool CanView,
    bool CanAdd,
    bool CanEdit,
    bool CanDelete
);

// ============================================================
// REVIEW DTOs
// ============================================================

public class ReviewDto
{
    public int ReviewId { get; set; }
    public int ProductId { get; set; }
    public string CustomerName { get; set; } = "";
    public int Rating { get; set; }
    public string? Title { get; set; }
    public string? Body { get; set; }
    public bool IsApproved { get; set; }
    public DateTime CreatedAt { get; set; }
    public double AvgRating { get; set; }
    public int TotalCount { get; set; }
}

public record CreateReviewRequest(int ProductId, int Rating, string? Title, string? Body);
public record ModerateReviewRequest(bool IsApproved, bool IsHidden);

// ============================================================
// SETTINGS DTOs
// ============================================================

public class SettingDto
{
    public int SettingId { get; set; }
    public string SettingKey { get; set; } = "";
    public string? SettingValue { get; set; }
    public string DataType { get; set; } = "";
    public string Category { get; set; } = "";
    public string Label { get; set; } = "";
    public bool IsPublic { get; set; }
}

public record UpdateSettingRequest(string SettingKey, string? SettingValue);

// ============================================================
// AUDIT DTOs
// ============================================================

public class AuditLogDto
{
    public long AuditId { get; set; }
    public string TableName { get; set; } = "";
    public string RecordId { get; set; } = "";
    public string Action { get; set; } = "";
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? ChangedByName { get; set; }
    public string? IPAddress { get; set; }
    public int TotalCount { get; set; }
}

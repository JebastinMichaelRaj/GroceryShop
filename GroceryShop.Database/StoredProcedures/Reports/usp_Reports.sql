-- ============================================================
-- Reports Stored Procedures
-- ============================================================
USE GroceryShopDB;
GO

-- usp_GetSalesReport
CREATE OR ALTER PROCEDURE usp_GetSalesReport
    @StartDate  DATETIME2,
    @EndDate    DATETIME2,
    @CategoryId INT = NULL,
    @StaffId    INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    -- Summary
    SELECT COUNT(DISTINCT o.OrderId) AS TotalOrders,
           SUM(o.TotalAmount) AS TotalRevenue,
           SUM(o.TaxAmount) AS TotalTax,
           SUM(o.DiscountAmount) AS TotalDiscounts,
           AVG(o.TotalAmount) AS AvgOrderValue,
           SUM(CASE WHEN o.Status = 'Delivered' THEN 1 ELSE 0 END) AS DeliveredOrders,
           SUM(CASE WHEN o.Status = 'Cancelled' THEN 1 ELSE 0 END) AS CancelledOrders
    FROM Orders o
    WHERE o.CreatedAt BETWEEN @StartDate AND @EndDate
      AND (@StaffId IS NULL OR o.AssignedStaffId = @StaffId);

    -- Daily breakdown
    SELECT CAST(o.CreatedAt AS DATE) AS [Date],
           COUNT(*) AS Orders,
           SUM(o.TotalAmount) AS Revenue
    FROM Orders o
    WHERE o.CreatedAt BETWEEN @StartDate AND @EndDate
      AND o.Status != 'Cancelled'
    GROUP BY CAST(o.CreatedAt AS DATE)
    ORDER BY [Date];

    -- Top products
    SELECT TOP 10 p.ProductId, p.Name, p.SKU,
           SUM(oi.Quantity) AS TotalQtySold,
           SUM(oi.LineTotal) AS TotalRevenue
    FROM OrderItems oi
    INNER JOIN Orders o ON oi.OrderId = o.OrderId
    INNER JOIN Products p ON oi.ProductId = p.ProductId
    WHERE o.CreatedAt BETWEEN @StartDate AND @EndDate
      AND o.Status != 'Cancelled'
      AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
    GROUP BY p.ProductId, p.Name, p.SKU
    ORDER BY TotalRevenue DESC;
END
GO

-- usp_GetInventoryValuationReport
CREATE OR ALTER PROCEDURE usp_GetInventoryValuationReport
    @CategoryId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.ProductId, p.Name, p.SKU,
           c.Name AS CategoryName,
           p.StockQuantity, p.CostPrice, p.SellingPrice,
           p.StockQuantity * p.CostPrice AS CostValue,
           p.StockQuantity * p.SellingPrice AS RetailValue,
           (p.StockQuantity * p.SellingPrice) - (p.StockQuantity * p.CostPrice) AS PotentialProfit,
           CASE WHEN p.StockQuantity <= p.LowStockThreshold THEN 'Low'
                WHEN p.StockQuantity <= p.ReorderLevel THEN 'Reorder'
                ELSE 'OK' END AS StockStatus
    FROM Products p
    INNER JOIN Categories c ON p.CategoryId = c.CategoryId
    WHERE p.IsActive = 1
      AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
    ORDER BY CostValue DESC;
END
GO

-- usp_GetStaffPerformanceReport
CREATE OR ALTER PROCEDURE usp_GetStaffPerformanceReport
    @StartDate DATETIME2,
    @EndDate   DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.UserId, u.FullName, sp.EmployeeCode,
           COUNT(o.OrderId) AS TotalDeliveries,
           SUM(o.TotalAmount) AS TotalDeliveryValue,
           AVG(DATEDIFF(HOUR, o.CreatedAt, o.DeliveredAt)) AS AvgDeliveryHours,
           SUM(CASE WHEN o.Status = 'Delivered' THEN 1 ELSE 0 END) AS Completed,
           SUM(CASE WHEN o.Status = 'Cancelled' THEN 1 ELSE 0 END) AS Cancelled
    FROM StaffProfiles sp
    INNER JOIN Users u ON sp.UserId = u.UserId
    LEFT JOIN Orders o ON o.AssignedStaffId = sp.StaffId
      AND o.CreatedAt BETWEEN @StartDate AND @EndDate
    GROUP BY u.UserId, u.FullName, sp.EmployeeCode
    ORDER BY TotalDeliveries DESC;
END
GO

-- ============================================================
-- Menu & Permission Stored Procedures
-- ============================================================

-- usp_GetAllMenus
CREATE OR ALTER PROCEDURE usp_GetAllMenus
AS
BEGIN
    SET NOCOUNT ON;
    SELECT m.MenuId, m.ParentMenuId, m.Title, m.Icon, m.Url,
           m.Controller, m.Action, m.DisplayOrder, m.IsActive,
           p.Title AS ParentTitle
    FROM Menus m
    LEFT JOIN Menus p ON m.ParentMenuId = p.MenuId
    ORDER BY m.DisplayOrder;
END
GO

-- usp_SaveRoleMenuPermissions
CREATE OR ALTER PROCEDURE usp_SaveRoleMenuPermissions
    @RoleId  INT,
    @MenuId  INT,
    @CanView BIT,
    @CanAdd  BIT,
    @CanEdit BIT,
    @CanDelete BIT,
    @UpdatedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM RoleMenuPermissions WHERE RoleId = @RoleId AND MenuId = @MenuId)
        UPDATE RoleMenuPermissions
        SET CanView = @CanView, CanAdd = @CanAdd, CanEdit = @CanEdit, CanDelete = @CanDelete
        WHERE RoleId = @RoleId AND MenuId = @MenuId;
    ELSE
        INSERT INTO RoleMenuPermissions (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete)
        VALUES (@RoleId, @MenuId, @CanView, @CanAdd, @CanEdit, @CanDelete);
END
GO

-- usp_GetRolePermissions
CREATE OR ALTER PROCEDURE usp_GetRolePermissions
    @RoleId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT m.MenuId, m.Title, m.ParentMenuId,
           ISNULL(rmp.CanView,0) AS CanView,
           ISNULL(rmp.CanAdd,0) AS CanAdd,
           ISNULL(rmp.CanEdit,0) AS CanEdit,
           ISNULL(rmp.CanDelete,0) AS CanDelete
    FROM Menus m
    LEFT JOIN RoleMenuPermissions rmp ON m.MenuId = rmp.MenuId AND rmp.RoleId = @RoleId
    WHERE m.IsActive = 1
    ORDER BY m.DisplayOrder;
END
GO

-- ============================================================
-- Coupon Stored Procedures
-- ============================================================

-- usp_GetCoupons
CREATE OR ALTER PROCEDURE usp_GetCoupons
    @IsActive BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.*, 
           CASE WHEN c.EndDate < GETUTCDATE() THEN 1 ELSE 0 END AS IsExpired
    FROM Coupons c
    WHERE (@IsActive IS NULL OR c.IsActive = @IsActive)
    ORDER BY c.CreatedAt DESC;
END
GO

-- usp_CreateCoupon
CREATE OR ALTER PROCEDURE usp_CreateCoupon
    @Code           NVARCHAR(50),
    @Description    NVARCHAR(200) = NULL,
    @CouponType     NVARCHAR(30),
    @DiscountValue  DECIMAL(18,2),
    @MinOrderAmount DECIMAL(18,2) = 0,
    @MaxDiscount    DECIMAL(18,2) = NULL,
    @UsageLimitTotal INT = NULL,
    @UsageLimitUser  INT = NULL,
    @StartDate      DATETIME2,
    @EndDate        DATETIME2,
    @CreatedBy      INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Coupons WHERE Code = @Code)
    BEGIN
        RAISERROR('Coupon code already exists.', 16, 1); RETURN;
    END

    INSERT INTO Coupons (Code, Description, CouponType, DiscountValue, MinOrderAmount,
        MaxDiscount, UsageLimitTotal, UsageLimitUser, StartDate, EndDate)
    VALUES (@Code, @Description, @CouponType, @DiscountValue, @MinOrderAmount,
        @MaxDiscount, @UsageLimitTotal, @UsageLimitUser, @StartDate, @EndDate);

    SELECT SCOPE_IDENTITY() AS CouponId;
END
GO

-- usp_ValidateCoupon
CREATE OR ALTER PROCEDURE usp_ValidateCoupon
    @Code        NVARCHAR(50),
    @OrderAmount DECIMAL(18,2),
    @UserId      INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @CouponId INT, @CouponType NVARCHAR(30), @DiscVal DECIMAL(18,2),
            @UsageLimitUser INT, @MinOrder DECIMAL(18,2), @MaxDisc DECIMAL(18,2);

    SELECT @CouponId = CouponId, @CouponType = CouponType, @DiscVal = DiscountValue,
           @UsageLimitUser = UsageLimitUser, @MinOrder = MinOrderAmount, @MaxDisc = MaxDiscount
    FROM Coupons
    WHERE Code = @Code AND IsActive = 1
      AND StartDate <= GETUTCDATE() AND EndDate >= GETUTCDATE();

    IF @CouponId IS NULL
    BEGIN
        SELECT 0 AS IsValid, 'Coupon not found or expired.' AS Message;
        RETURN;
    END

    IF @OrderAmount < @MinOrder
    BEGIN
        SELECT 0 AS IsValid, 'Minimum order amount not met.' AS Message; RETURN;
    END

    IF @UserId IS NOT NULL AND @UsageLimitUser IS NOT NULL
    BEGIN
        DECLARE @UserUsages INT;
        SELECT @UserUsages = COUNT(*) FROM CouponUsages
        WHERE CouponId = @CouponId AND UserId = @UserId;
        IF @UserUsages >= @UsageLimitUser
        BEGIN
            SELECT 0 AS IsValid, 'You have reached the usage limit for this coupon.' AS Message;
            RETURN;
        END
    END

    DECLARE @DiscountAmount DECIMAL(18,2) = 0, @FreeDelivery BIT = 0;
    IF @CouponType = 'Percentage'
        SET @DiscountAmount = CASE WHEN @MaxDisc IS NOT NULL
            THEN LEAST(@OrderAmount * @DiscVal / 100, @MaxDisc)
            ELSE @OrderAmount * @DiscVal / 100 END;
    ELSE IF @CouponType = 'Fixed'
        SET @DiscountAmount = @DiscVal;
    ELSE IF @CouponType = 'FreeDelivery'
        SET @FreeDelivery = 1;

    SELECT 1 AS IsValid, 'Coupon applied.' AS Message,
           @CouponId AS CouponId, @CouponType AS CouponType,
           @DiscountAmount AS DiscountAmount, @FreeDelivery AS FreeDelivery;
END
GO

-- ============================================================
-- Feedback Stored Procedures
-- ============================================================

-- usp_CreateReview
CREATE OR ALTER PROCEDURE usp_CreateReview
    @ProductId  INT,
    @CustomerId INT,
    @Rating     TINYINT,
    @Title      NVARCHAR(200) = NULL,
    @Body       NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    -- Verify customer purchased this product
    IF NOT EXISTS (
        SELECT 1 FROM OrderItems oi
        INNER JOIN Orders o ON oi.OrderId = o.OrderId
        WHERE o.CustomerId = @CustomerId
          AND oi.ProductId = @ProductId
          AND o.Status = 'Delivered'
    )
    BEGIN
        RAISERROR('You can only review products you have purchased.', 16, 1);
        RETURN;
    END

    INSERT INTO ProductReviews (ProductId, CustomerId, Rating, Title, Body)
    VALUES (@ProductId, @CustomerId, @Rating, @Title, @Body);
    SELECT SCOPE_IDENTITY() AS ReviewId;
END
GO

-- usp_GetProductReviews
CREATE OR ALTER PROCEDURE usp_GetProductReviews
    @ProductId   INT,
    @IsApproved  BIT = 1,
    @Page        INT = 1,
    @PageSize    INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT pr.ReviewId, pr.Rating, pr.Title, pr.Body, pr.CreatedAt, pr.IsApproved,
           c.FullName AS CustomerName,
           COUNT(*) OVER() AS TotalCount,
           AVG(CAST(pr2.Rating AS FLOAT)) OVER() AS AvgRating
    FROM ProductReviews pr
    INNER JOIN Customers c ON pr.CustomerId = c.CustomerId
    INNER JOIN ProductReviews pr2 ON pr2.ProductId = @ProductId AND pr2.IsApproved = 1
    WHERE pr.ProductId = @ProductId
      AND (@IsApproved IS NULL OR pr.IsApproved = @IsApproved)
      AND pr.IsHidden = 0
    ORDER BY pr.CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- usp_ModerateReview
CREATE OR ALTER PROCEDURE usp_ModerateReview
    @ReviewId   INT,
    @IsApproved BIT,
    @IsHidden   BIT,
    @ModBy      INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE ProductReviews
    SET IsApproved = @IsApproved, IsHidden = @IsHidden
    WHERE ReviewId = @ReviewId;
END
GO

-- usp_CreateNotification
CREATE OR ALTER PROCEDURE usp_CreateNotification
    @UserId     INT,
    @Title      NVARCHAR(200),
    @Message    NVARCHAR(500),
    @Type       NVARCHAR(30) = 'Info',
    @ActionUrl  NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Notifications (UserId, Title, Message, Type, ActionUrl)
    VALUES (@UserId, @Title, @Message, @Type, @ActionUrl);
    SELECT SCOPE_IDENTITY() AS NotificationId;
END
GO

-- usp_GetUserNotifications
CREATE OR ALTER PROCEDURE usp_GetUserNotifications
    @UserId   INT,
    @UnreadOnly BIT = 0,
    @Page     INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT NotificationId, Title, Message, Type, IsRead, ActionUrl, CreatedAt,
           COUNT(*) OVER() AS TotalCount,
           SUM(CASE WHEN IsRead = 0 THEN 1 ELSE 0 END) OVER() AS UnreadCount
    FROM Notifications
    WHERE UserId = @UserId
      AND (@UnreadOnly = 0 OR IsRead = 0)
    ORDER BY CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- usp_MarkNotificationsRead
CREATE OR ALTER PROCEDURE usp_MarkNotificationsRead
    @UserId         INT,
    @NotificationId INT = NULL  -- NULL = mark all
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Notifications
    SET IsRead = 1, ReadAt = GETUTCDATE()
    WHERE UserId = @UserId
      AND (@NotificationId IS NULL OR NotificationId = @NotificationId)
      AND IsRead = 0;
END
GO

-- usp_GetSettings
CREATE OR ALTER PROCEDURE usp_GetSettings
    @Category NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT SettingId, SettingKey, SettingValue, DataType, Category, Label, IsPublic, UpdatedAt
    FROM StoreSettings
    WHERE (@Category IS NULL OR Category = @Category)
    ORDER BY Category, Label;
END
GO

-- usp_UpdateSetting
CREATE OR ALTER PROCEDURE usp_UpdateSetting
    @SettingKey   NVARCHAR(100),
    @SettingValue NVARCHAR(MAX),
    @UpdatedBy    INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE StoreSettings
    SET SettingValue = @SettingValue, UpdatedAt = GETUTCDATE(), UpdatedBy = @UpdatedBy
    WHERE SettingKey = @SettingKey;
END
GO

-- usp_GetAuditLogs
CREATE OR ALTER PROCEDURE usp_GetAuditLogs
    @TableName NVARCHAR(100) = NULL,
    @RecordId  NVARCHAR(50) = NULL,
    @StartDate DATETIME2 = NULL,
    @EndDate   DATETIME2 = NULL,
    @Page      INT = 1,
    @PageSize  INT = 50
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT al.AuditId, al.TableName, al.RecordId, al.Action,
           al.OldValues, al.NewValues, al.ChangedAt, al.IPAddress,
           u.FullName AS ChangedByName,
           COUNT(*) OVER() AS TotalCount
    FROM AuditLogs al
    LEFT JOIN Users u ON al.ChangedBy = u.UserId
    WHERE (@TableName IS NULL OR al.TableName = @TableName)
      AND (@RecordId IS NULL OR al.RecordId = @RecordId)
      AND (@StartDate IS NULL OR al.ChangedAt >= @StartDate)
      AND (@EndDate IS NULL OR al.ChangedAt <= @EndDate)
    ORDER BY al.ChangedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- ============================================================
-- Order & Delivery Stored Procedures
-- ============================================================
USE GroceryShopDB;
GO

-- usp_CreateOrder
CREATE OR ALTER PROCEDURE usp_CreateOrder
    @CustomerId      INT,
    @AddressId       INT = NULL,
    @CouponCode      NVARCHAR(50) = NULL,
    @PaymentMethod   NVARCHAR(30) = NULL,
    @Notes           NVARCHAR(500) = NULL,
    @CreatedBy       INT = NULL,
    -- JSON array of items: [{ProductId, Quantity, UnitPrice}]
    @ItemsJson       NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY
        -- Generate order number
        DECLARE @OrderNumber NVARCHAR(20) =
            'ORD' + FORMAT(GETUTCDATE(), 'yyyyMMdd') +
            RIGHT('0000' + CAST(NEXT VALUE FOR TEMP_SEQ AS NVARCHAR), 4);

        -- Parse items from JSON
        CREATE TABLE #Items (
            ProductId  INT,
            Quantity   DECIMAL(18,3),
            UnitPrice  DECIMAL(18,2)
        );

        INSERT INTO #Items (ProductId, Quantity, UnitPrice)
        SELECT ProductId, Quantity, UnitPrice
        FROM OPENJSON(@ItemsJson)
        WITH (
            ProductId INT '$.ProductId',
            Quantity  DECIMAL(18,3) '$.Quantity',
            UnitPrice DECIMAL(18,2) '$.UnitPrice'
        );

        -- Validate stock
        IF EXISTS (
            SELECT 1 FROM #Items i
            INNER JOIN Products p ON i.ProductId = p.ProductId
            WHERE p.StockQuantity < i.Quantity
        )
        BEGIN
            RAISERROR('One or more products have insufficient stock.', 16, 1);
            ROLLBACK; RETURN;
        END

        -- Calc subtotal
        DECLARE @SubTotal DECIMAL(18,2);
        SELECT @SubTotal = SUM(Quantity * UnitPrice) FROM #Items;

        -- Apply coupon
        DECLARE @CouponId INT = NULL;
        DECLARE @DiscountAmount DECIMAL(18,2) = 0;
        DECLARE @DeliveryCharge DECIMAL(18,2) = 50; -- Default delivery

        IF @CouponCode IS NOT NULL
        BEGIN
            DECLARE @CouponType NVARCHAR(30), @DiscVal DECIMAL(18,2),
                    @MinOrder DECIMAL(18,2), @MaxDisc DECIMAL(18,2),
                    @UsedCount INT, @UsageLimitTotal INT;

            SELECT @CouponId = CouponId, @CouponType = CouponType,
                   @DiscVal = DiscountValue, @MinOrder = MinOrderAmount,
                   @MaxDisc = MaxDiscount, @UsedCount = UsedCount,
                   @UsageLimitTotal = UsageLimitTotal
            FROM Coupons
            WHERE Code = @CouponCode AND IsActive = 1
              AND StartDate <= GETUTCDATE() AND EndDate >= GETUTCDATE();

            IF @CouponId IS NOT NULL AND @SubTotal >= @MinOrder
            BEGIN
                IF @CouponType = 'Percentage'
                    SET @DiscountAmount = CASE
                        WHEN @MaxDisc IS NOT NULL
                        THEN LEAST(@SubTotal * @DiscVal / 100, @MaxDisc)
                        ELSE @SubTotal * @DiscVal / 100
                    END;
                ELSE IF @CouponType = 'Fixed'
                    SET @DiscountAmount = @DiscVal;
                ELSE IF @CouponType = 'FreeDelivery'
                    SET @DeliveryCharge = 0;

                UPDATE Coupons SET UsedCount = UsedCount + 1 WHERE CouponId = @CouponId;
            END
        END

        -- Calc tax
        DECLARE @TaxAmount DECIMAL(18,2);
        SELECT @TaxAmount = SUM(i.Quantity * i.UnitPrice * p.TaxPercent / 100)
        FROM #Items i
        INNER JOIN Products p ON i.ProductId = p.ProductId;

        DECLARE @TotalAmount DECIMAL(18,2) =
            @SubTotal - @DiscountAmount + @DeliveryCharge + ISNULL(@TaxAmount, 0);

        -- Insert order
        INSERT INTO Orders (OrderNumber, CustomerId, AddressId, CouponId, Status,
            SubTotal, DiscountAmount, DeliveryCharge, TaxAmount, TotalAmount,
            PaymentMethod, Notes, CreatedBy, ExpectedDelivery)
        VALUES (@OrderNumber, @CustomerId, @AddressId, @CouponId, 'Pending',
            @SubTotal, @DiscountAmount, @DeliveryCharge, ISNULL(@TaxAmount,0), @TotalAmount,
            @PaymentMethod, @Notes, @CreatedBy,
            DATEADD(DAY, 2, GETUTCDATE()));

        DECLARE @OrderId INT = SCOPE_IDENTITY();

        -- Insert items & deduct stock
        INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice, TaxPct, LineTotal)
        SELECT @OrderId, i.ProductId, i.Quantity, i.UnitPrice,
               p.TaxPercent, i.Quantity * i.UnitPrice
        FROM #Items i
        INNER JOIN Products p ON i.ProductId = p.ProductId;

        -- Deduct stock
        UPDATE p
        SET p.StockQuantity = p.StockQuantity - i.Quantity, p.UpdatedAt = GETUTCDATE()
        FROM Products p
        INNER JOIN #Items i ON p.ProductId = i.ProductId;

        -- Stock movement records
        INSERT INTO StockMovements (ProductId, MovementType, Quantity, Reference, MovedBy)
        SELECT i.ProductId, 'StockOut', i.Quantity, @OrderNumber, @CreatedBy
        FROM #Items i;

        -- Initial status history
        INSERT INTO OrderStatusHistory (OrderId, OldStatus, NewStatus, Note, ChangedBy)
        VALUES (@OrderId, NULL, 'Pending', 'Order created', @CreatedBy);

        -- Coupon usage record
        IF @CouponId IS NOT NULL
            INSERT INTO CouponUsages (CouponId, OrderId, UserId)
            VALUES (@CouponId, @OrderId, @CreatedBy);

        DROP TABLE #Items;
        COMMIT;

        SELECT @OrderId AS OrderId, @OrderNumber AS OrderNumber,
               @TotalAmount AS TotalAmount;

        --EXEC usp_WriteAuditLog 'Orders', CAST(@OrderId AS NVARCHAR), 'INSERT',  NULL, NULL, @CreatedBy, NULL;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

-- usp_GetOrderById
CREATE OR ALTER PROCEDURE usp_GetOrderById
    @OrderId INT
AS
BEGIN
    SET NOCOUNT ON;
    -- Order header
    SELECT o.*, c.FullName AS CustomerName, c.Email AS CustomerEmail,
           c.Phone AS CustomerPhone,
           a.Line1, a.Line2, a.City, a.State, a.PostalCode,
           cp.Code AS CouponCode,
           s.UserId AS AssignedStaffUserId,
           u.FullName AS AssignedStaffName
    FROM Orders o
    INNER JOIN Customers c ON o.CustomerId = c.CustomerId
    LEFT JOIN Addresses a ON o.AddressId = a.AddressId
    LEFT JOIN Coupons cp ON o.CouponId = cp.CouponId
    LEFT JOIN StaffProfiles s ON o.AssignedStaffId = s.StaffId
    LEFT JOIN Users u ON s.UserId = u.UserId
    WHERE o.OrderId = @OrderId;

    -- Order items
    SELECT oi.OrderItemId, oi.ProductId, p.Name AS ProductName, p.SKU,
           oi.Quantity, oi.UnitPrice, oi.DiscountPct, oi.TaxPct, oi.LineTotal,
           un.Symbol AS UnitSymbol,
           (SELECT TOP 1 ImageUrl FROM ProductImages
            WHERE ProductId = p.ProductId AND IsPrimary = 1) AS ImageUrl
    FROM OrderItems oi
    INNER JOIN Products p ON oi.ProductId = p.ProductId
    INNER JOIN Units un ON p.UnitId = un.UnitId
    WHERE oi.OrderId = @OrderId;

    -- Status history
    SELECT osh.HistoryId, osh.OldStatus, osh.NewStatus, osh.Note,
           osh.ChangedAt, u.FullName AS ChangedByName
    FROM OrderStatusHistory osh
    LEFT JOIN Users u ON osh.ChangedBy = u.UserId
    WHERE osh.OrderId = @OrderId
    ORDER BY osh.ChangedAt;
END
GO

-- usp_GetOrders (paged, filtered)
CREATE OR ALTER PROCEDURE usp_GetOrders
    @CustomerId INT = NULL,
    @Status     NVARCHAR(30) = NULL,
    @StartDate  DATETIME2 = NULL,
    @EndDate    DATETIME2 = NULL,
    @Search     NVARCHAR(200) = NULL,
    @Page       INT = 1,
    @PageSize   INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT o.OrderId, o.OrderNumber, o.Status, o.TotalAmount, o.CreatedAt,
           o.PaymentStatus, o.PaymentMethod, o.DeliveredAt,
           c.FullName AS CustomerName, c.Email AS CustomerEmail,
           COUNT(*) OVER() AS TotalCount,
           (SELECT COUNT(*) FROM OrderItems WHERE OrderId = o.OrderId) AS ItemCount
    FROM Orders o
    INNER JOIN Customers c ON o.CustomerId = c.CustomerId
    WHERE (@CustomerId IS NULL OR o.CustomerId = @CustomerId)
      AND (@Status IS NULL OR o.Status = @Status)
      AND (@StartDate IS NULL OR o.CreatedAt >= @StartDate)
      AND (@EndDate IS NULL OR o.CreatedAt <= @EndDate)
      AND (@Search IS NULL OR o.OrderNumber LIKE '%' + @Search + '%'
           OR c.FullName LIKE '%' + @Search + '%')
    ORDER BY o.CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- usp_UpdateOrderStatus
CREATE OR ALTER PROCEDURE usp_UpdateOrderStatus
    @OrderId    INT,
    @NewStatus  NVARCHAR(30),
    @Note       NVARCHAR(300) = NULL,
    @ChangedBy  INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY
        DECLARE @OldStatus NVARCHAR(30);
        SELECT @OldStatus = Status FROM Orders WHERE OrderId = @OrderId;

        -- Validate transitions
        DECLARE @Valid BIT = 0;
        IF (@OldStatus = 'Pending'    AND @NewStatus IN ('Confirmed','Cancelled')) SET @Valid = 1;
        IF (@OldStatus = 'Confirmed'  AND @NewStatus IN ('Packed','Cancelled'))    SET @Valid = 1;
        IF (@OldStatus = 'Packed'     AND @NewStatus IN ('Dispatched','Cancelled')) SET @Valid = 1;
        IF (@OldStatus = 'Dispatched' AND @NewStatus = 'Delivered')                SET @Valid = 1;

        IF @Valid = 0
        BEGIN
            RAISERROR('Invalid status transition.', 16, 1);
            ROLLBACK; RETURN;
        END

        UPDATE Orders
        SET Status = @NewStatus, UpdatedAt = GETUTCDATE(),
            DeliveredAt = CASE WHEN @NewStatus = 'Delivered' THEN GETUTCDATE() ELSE DeliveredAt END
        WHERE OrderId = @OrderId;

        INSERT INTO OrderStatusHistory (OrderId, OldStatus, NewStatus, Note, ChangedBy)
        VALUES (@OrderId, @OldStatus, @NewStatus, @Note, @ChangedBy);

        -- Restore stock if cancelled
        IF @NewStatus = 'Cancelled'
        BEGIN
            UPDATE p
            SET p.StockQuantity = p.StockQuantity + oi.Quantity, p.UpdatedAt = GETUTCDATE()
            FROM Products p
            INNER JOIN OrderItems oi ON p.ProductId = oi.ProductId
            WHERE oi.OrderId = @OrderId;

            INSERT INTO StockMovements (ProductId, MovementType, Quantity, Reference, MovedBy)
            SELECT ProductId, 'Return', Quantity,
                   (SELECT OrderNumber FROM Orders WHERE OrderId = @OrderId),
                   @ChangedBy
            FROM OrderItems WHERE OrderId = @OrderId;
        END

        COMMIT;
       -- EXEC usp_WriteAuditLog 'Orders', CAST(@OrderId AS NVARCHAR), 'UPDATE', @OldStatus, @NewStatus, @ChangedBy, NULL;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

-- usp_AssignDeliveryStaff
CREATE OR ALTER PROCEDURE usp_AssignDeliveryStaff
    @OrderId    INT,
    @StaffId    INT,
    @AssignedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Orders SET AssignedStaffId = @StaffId, UpdatedAt = GETUTCDATE()
    WHERE OrderId = @OrderId;

    INSERT INTO OrderStatusHistory (OrderId, OldStatus, NewStatus, Note, ChangedBy)
    SELECT OrderId, Status, Status,
           'Assigned to delivery staff', @AssignedBy
    FROM Orders WHERE OrderId = @OrderId;
END
GO

-- usp_GetDashboardStats
CREATE OR ALTER PROCEDURE usp_GetDashboardStats
AS
BEGIN
    SET NOCOUNT ON;

    -- Today's stats
    SELECT
        (SELECT COUNT(*) FROM Orders WHERE CAST(CreatedAt AS DATE) = CAST(GETUTCDATE() AS DATE)) AS TodayOrders,
        (SELECT ISNULL(SUM(TotalAmount),0) FROM Orders
         WHERE CAST(CreatedAt AS DATE) = CAST(GETUTCDATE() AS DATE)
           AND Status != 'Cancelled') AS TodayRevenue,
        (SELECT COUNT(*) FROM Orders WHERE Status = 'Pending') AS PendingOrders,
        (SELECT COUNT(*) FROM Products WHERE IsActive = 1 AND StockQuantity <= LowStockThreshold) AS LowStockCount,
        (SELECT COUNT(*) FROM Customers) AS TotalCustomers,
        (SELECT COUNT(*) FROM Products WHERE IsActive = 1) AS TotalProducts,
        -- Month revenue
        (SELECT ISNULL(SUM(TotalAmount),0) FROM Orders
         WHERE YEAR(CreatedAt) = YEAR(GETUTCDATE())
           AND MONTH(CreatedAt) = MONTH(GETUTCDATE())
           AND Status != 'Cancelled') AS MonthRevenue,
        -- Total revenue
        (SELECT ISNULL(SUM(TotalAmount),0) FROM Orders
         WHERE Status = 'Delivered') AS TotalRevenue;

    -- Last 7 days daily revenue for chart
    SELECT CAST(CreatedAt AS DATE) AS [Date],
           SUM(TotalAmount) AS Revenue,
           COUNT(*) AS OrderCount
    FROM Orders
    WHERE CreatedAt >= DATEADD(DAY, -6, CAST(GETUTCDATE() AS DATE))
      AND Status != 'Cancelled'
    GROUP BY CAST(CreatedAt AS DATE)
    ORDER BY [Date];

    -- Recent orders
    SELECT TOP 5 o.OrderId, o.OrderNumber, o.Status, o.TotalAmount,
                 o.CreatedAt, c.FullName AS CustomerName
    FROM Orders o
    INNER JOIN Customers c ON o.CustomerId = c.CustomerId
    ORDER BY o.CreatedAt DESC;
END
GO

-- usp_GetActivityHeatmap (last 365 days)
CREATE OR ALTER PROCEDURE usp_GetActivityHeatmap
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CreatedAt AS DATE) AS [Date], COUNT(*) AS OrderCount
    FROM Orders
    WHERE CreatedAt >= DATEADD(DAY, -364, CAST(GETUTCDATE() AS DATE))
      AND Status != 'Cancelled'
    GROUP BY CAST(CreatedAt AS DATE)
    ORDER BY [Date];
END
GO

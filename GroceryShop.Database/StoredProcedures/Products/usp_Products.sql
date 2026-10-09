-- ============================================================
-- Product & Category Stored Procedures
-- ============================================================
USE GroceryShopDB;
GO

-- usp_GetAllCategories
CREATE OR ALTER PROCEDURE usp_GetAllCategories
    @IncludeInactive BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.CategoryId, c.ParentId, c.Name, c.Slug, c.Description,
           c.ImageUrl, c.DisplayOrder, c.IsActive, c.CreatedAt,
           p.Name AS ParentName,
           (SELECT COUNT(*) FROM Products WHERE CategoryId = c.CategoryId) AS ProductCount
    FROM Categories c
    LEFT JOIN Categories p ON c.ParentId = p.CategoryId
    WHERE (@IncludeInactive = 1 OR c.IsActive = 1)
    ORDER BY c.DisplayOrder, c.Name;
END
GO

-- usp_GetCategoryById
CREATE OR ALTER PROCEDURE usp_GetCategoryById
    @CategoryId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.CategoryId, c.ParentId, c.Name, c.Slug, c.Description,
           c.ImageUrl, c.DisplayOrder, c.IsActive, c.CreatedAt,
           p.Name AS ParentName
    FROM Categories c
    LEFT JOIN Categories p ON c.ParentId = p.CategoryId
    WHERE c.CategoryId = @CategoryId;
END
GO

-- usp_CreateCategory
CREATE OR ALTER PROCEDURE usp_CreateCategory
    @ParentId    INT = NULL,
    @Name        NVARCHAR(100),
    @Slug        NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @ImageUrl    NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @CreatedBy   INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Categories WHERE Slug = @Slug)
    BEGIN
        RAISERROR('Category slug already exists.', 16, 1); RETURN;
    END
    INSERT INTO Categories (ParentId, Name, Slug, Description, ImageUrl, DisplayOrder)
    VALUES (@ParentId, @Name, @Slug, @Description, @ImageUrl, @DisplayOrder);
    DECLARE @NewId INT = SCOPE_IDENTITY();
 --   EXEC usp_WriteAuditLog 'Categories', CAST(@NewId AS NVARCHAR), 'INSERT', NULL, NULL, @CreatedBy, NULL;
    SELECT @NewId AS CategoryId;
END
GO

-- usp_UpdateCategory
CREATE OR ALTER PROCEDURE usp_UpdateCategory
    @CategoryId  INT,
    @ParentId    INT = NULL,
    @Name        NVARCHAR(100),
    @Slug        NVARCHAR(100),
    @Description NVARCHAR(500) = NULL,
    @ImageUrl    NVARCHAR(500) = NULL,
    @DisplayOrder INT = 0,
    @IsActive    BIT = 1,
    @UpdatedBy   INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Categories
    SET ParentId = @ParentId, Name = @Name, Slug = @Slug,
        Description = @Description, ImageUrl = @ImageUrl,
        DisplayOrder = @DisplayOrder, IsActive = @IsActive
    WHERE CategoryId = @CategoryId;
END
GO

-- usp_DeleteCategory
CREATE OR ALTER PROCEDURE usp_DeleteCategory
    @CategoryId INT,
    @DeletedBy  INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Products WHERE CategoryId = @CategoryId AND IsActive = 1)
    BEGIN
        RAISERROR('Cannot delete category with active products.', 16, 1); RETURN;
    END
    UPDATE Categories SET IsActive = 0 WHERE CategoryId = @CategoryId;
END
GO

-- usp_GetProducts (paged, filtered)
CREATE OR ALTER PROCEDURE usp_GetProducts
    @CategoryId  INT = NULL,
    @Search      NVARCHAR(200) = NULL,
    @IsActive    BIT = NULL,
    @LowStock    BIT = 0,
    @Page        INT = 1,
    @PageSize    INT = 20,
    @SortBy      NVARCHAR(50) = 'CreatedAt',
    @SortDesc    BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT p.ProductId, p.Name, p.SKU, p.Barcode, p.SellingPrice, p.CostPrice,
           p.StockQuantity, p.LowStockThreshold, p.IsActive, p.IsFeatured,
           p.CreatedAt, p.TaxPercent,
           c.Name AS CategoryName, c.CategoryId,
           u.Name AS UnitName,
           (SELECT TOP 1 ImageUrl FROM ProductImages
            WHERE ProductId = p.ProductId AND IsPrimary = 1) AS PrimaryImage,
           COUNT(*) OVER() AS TotalCount,
           CASE WHEN p.StockQuantity <= p.LowStockThreshold THEN 1 ELSE 0 END AS IsLowStock
    FROM Products p
    INNER JOIN Categories c ON p.CategoryId = c.CategoryId
    INNER JOIN Units u ON p.UnitId = u.UnitId
    WHERE (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
      AND (@IsActive IS NULL OR p.IsActive = @IsActive)
      AND (@Search IS NULL OR p.Name LIKE '%' + @Search + '%'
           OR p.SKU LIKE '%' + @Search + '%'
           OR p.Barcode LIKE '%' + @Search + '%')
      AND (@LowStock = 0 OR p.StockQuantity <= p.LowStockThreshold)
    ORDER BY
        CASE WHEN @SortBy = 'Name' AND @SortDesc = 0 THEN p.Name END ASC,
        CASE WHEN @SortBy = 'Name' AND @SortDesc = 1 THEN p.Name END DESC,
        CASE WHEN @SortBy = 'Price' AND @SortDesc = 0 THEN p.SellingPrice END ASC,
        CASE WHEN @SortBy = 'Price' AND @SortDesc = 1 THEN p.SellingPrice END DESC,
        CASE WHEN @SortBy = 'Stock' AND @SortDesc = 0 THEN p.StockQuantity END ASC,
        CASE WHEN @SortBy = 'Stock' AND @SortDesc = 1 THEN p.StockQuantity END DESC,
        p.CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- usp_GetProductById
CREATE OR ALTER PROCEDURE usp_GetProductById
    @ProductId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.*, c.Name AS CategoryName, u.Name AS UnitName, u.Symbol AS UnitSymbol,
           u2.FullName AS CreatedByName
    FROM Products p
    INNER JOIN Categories c ON p.CategoryId = c.CategoryId
    INNER JOIN Units u ON p.UnitId = u.UnitId
    LEFT JOIN Users u2 ON p.CreatedBy = u2.UserId
    WHERE p.ProductId = @ProductId;

    -- Also return images
    SELECT ImageId, ImageUrl, IsPrimary, SortOrder
    FROM ProductImages WHERE ProductId = @ProductId
    ORDER BY SortOrder;
END
GO

-- usp_GetProductByBarcode
CREATE OR ALTER PROCEDURE usp_GetProductByBarcode
    @Barcode NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.ProductId, p.Name, p.SKU, p.Barcode, p.SellingPrice,
           p.StockQuantity, p.TaxPercent, c.Name AS CategoryName,
           u.Symbol AS UnitSymbol,
           (SELECT TOP 1 ImageUrl FROM ProductImages
            WHERE ProductId = p.ProductId AND IsPrimary = 1) AS PrimaryImage
    FROM Products p
    INNER JOIN Categories c ON p.CategoryId = c.CategoryId
    INNER JOIN Units u ON p.UnitId = u.UnitId
    WHERE p.Barcode = @Barcode AND p.IsActive = 1;
END
GO

-- usp_CreateProduct
CREATE OR ALTER PROCEDURE usp_CreateProduct
    @CategoryId        INT,
    @UnitId            INT,
    @Name              NVARCHAR(200),
    @Slug              NVARCHAR(200),
    @SKU               NVARCHAR(50),
    @Barcode           NVARCHAR(50) = NULL,
    @Description       NVARCHAR(MAX) = NULL,
    @CostPrice         DECIMAL(18,2),
    @SellingPrice      DECIMAL(18,2),
    @MRP               DECIMAL(18,2) = NULL,
    @StockQuantity     DECIMAL(18,3) = 0,
    @LowStockThreshold DECIMAL(18,3) = 10,
    @ReorderLevel      DECIMAL(18,3) = 20,
    @TaxPercent        DECIMAL(5,2)  = 0,
    @Weight            DECIMAL(10,3) = NULL,
    @IsFeatured        BIT = 0,
    @CreatedBy         INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Products WHERE SKU = @SKU)
    BEGIN
        RAISERROR('SKU already exists.', 16, 1); RETURN;
    END

    INSERT INTO Products (CategoryId, UnitId, Name, Slug, SKU, Barcode, Description,
        CostPrice, SellingPrice, MRP, StockQuantity, LowStockThreshold, ReorderLevel,
        TaxPercent, Weight, IsFeatured, CreatedBy)
    VALUES (@CategoryId, @UnitId, @Name, @Slug, @SKU, @Barcode, @Description,
        @CostPrice, @SellingPrice, @MRP, @StockQuantity, @LowStockThreshold, @ReorderLevel,
        @TaxPercent, @Weight, @IsFeatured, @CreatedBy);

    DECLARE @NewId INT = SCOPE_IDENTITY();

    -- Record initial stock movement
    IF @StockQuantity > 0
        INSERT INTO StockMovements (ProductId, MovementType, Quantity, Reference, MovedBy)
        VALUES (@NewId, 'StockIn', @StockQuantity, 'Initial Stock', @CreatedBy);

   -- EXEC usp_WriteAuditLog 'Products', CAST(@NewId AS NVARCHAR), 'INSERT', NULL, NULL, @CreatedBy, NULL;

    SELECT @NewId AS ProductId;
END
GO

-- usp_UpdateProduct
CREATE OR ALTER PROCEDURE usp_UpdateProduct
    @ProductId         INT,
    @CategoryId        INT,
    @UnitId            INT,
    @Name              NVARCHAR(200),
    @Slug              NVARCHAR(200),
    @SKU               NVARCHAR(50),
    @Barcode           NVARCHAR(50) = NULL,
    @Description       NVARCHAR(MAX) = NULL,
    @CostPrice         DECIMAL(18,2),
    @SellingPrice      DECIMAL(18,2),
    @MRP               DECIMAL(18,2) = NULL,
    @LowStockThreshold DECIMAL(18,3) = 10,
    @ReorderLevel      DECIMAL(18,3) = 20,
    @TaxPercent        DECIMAL(5,2)  = 0,
    @Weight            DECIMAL(10,3) = NULL,
    @IsFeatured        BIT = 0,
    @IsActive          BIT = 1,
    @UpdatedBy         INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Products
    SET CategoryId = @CategoryId, UnitId = @UnitId, Name = @Name, Slug = @Slug,
        SKU = @SKU, Barcode = @Barcode, Description = @Description,
        CostPrice = @CostPrice, SellingPrice = @SellingPrice, MRP = @MRP,
        LowStockThreshold = @LowStockThreshold, ReorderLevel = @ReorderLevel,
        TaxPercent = @TaxPercent, Weight = @Weight, IsFeatured = @IsFeatured,
        IsActive = @IsActive, UpdatedAt = GETUTCDATE()
    WHERE ProductId = @ProductId;
END
GO

-- usp_AdjustStock
CREATE OR ALTER PROCEDURE usp_AdjustStock
    @ProductId   INT,
    @Quantity    DECIMAL(18,3),
    @MovType     NVARCHAR(30),  -- 'StockIn','StockOut','Adjustment','Return'
    @Reference   NVARCHAR(100) = NULL,
    @Notes       NVARCHAR(300) = NULL,
    @MovedBy     INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY
        DECLARE @CurrentStock DECIMAL(18,3);
        SELECT @CurrentStock = StockQuantity FROM Products WHERE ProductId = @ProductId;

        IF @MovType IN ('StockOut') AND @CurrentStock < @Quantity
        BEGIN
            RAISERROR('Insufficient stock.', 16, 1);
            ROLLBACK; RETURN;
        END

        DECLARE @Delta DECIMAL(18,3) = CASE
            WHEN @MovType IN ('StockIn','Return') THEN @Quantity
            ELSE -@Quantity
        END;

        UPDATE Products
        SET StockQuantity = StockQuantity + @Delta, UpdatedAt = GETUTCDATE()
        WHERE ProductId = @ProductId;

        INSERT INTO StockMovements (ProductId, MovementType, Quantity, Reference, Notes, MovedBy)
        VALUES (@ProductId, @MovType, @Quantity, @Reference, @Notes, @MovedBy);

        COMMIT;
    END TRY
    BEGIN CATCH
        ROLLBACK;
        THROW;
    END CATCH
END
GO

-- usp_GetLowStockProducts
CREATE OR ALTER PROCEDURE usp_GetLowStockProducts
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.ProductId, p.Name, p.SKU, p.StockQuantity, p.LowStockThreshold,
           p.ReorderLevel, c.Name AS CategoryName,
           (SELECT TOP 1 ImageUrl FROM ProductImages
            WHERE ProductId = p.ProductId AND IsPrimary = 1) AS PrimaryImage
    FROM Products p
    INNER JOIN Categories c ON p.CategoryId = c.CategoryId
    WHERE p.IsActive = 1 AND p.StockQuantity <= p.LowStockThreshold
    ORDER BY p.StockQuantity ASC;
END
GO

-- usp_GetReorderSuggestions
CREATE OR ALTER PROCEDURE usp_GetReorderSuggestions
AS
BEGIN
    SET NOCOUNT ON;
    -- Calculate avg daily sales over last 30 days
    ;WITH SalesVelocity AS (
        SELECT oi.ProductId,
               SUM(oi.Quantity) / 30.0 AS AvgDailySales
        FROM OrderItems oi
        INNER JOIN Orders o ON oi.OrderId = o.OrderId
        WHERE o.Status NOT IN ('Cancelled')
          AND o.CreatedAt >= DATEADD(DAY, -30, GETUTCDATE())
        GROUP BY oi.ProductId
    )
    SELECT p.ProductId, p.Name, p.SKU, p.StockQuantity, p.ReorderLevel,
           ISNULL(sv.AvgDailySales, 0) AS AvgDailySales,
           CASE WHEN ISNULL(sv.AvgDailySales, 0) > 0
                THEN CAST(p.StockQuantity / sv.AvgDailySales AS INT)
                ELSE 999
           END AS DaysOfStockLeft,
           CASE WHEN ISNULL(sv.AvgDailySales, 0) > 0
                THEN CEILING(sv.AvgDailySales * 14) -- 2 weeks supply
                ELSE p.ReorderLevel
           END AS SuggestedReorderQty
    FROM Products p
    LEFT JOIN SalesVelocity sv ON p.ProductId = sv.ProductId
    WHERE p.IsActive = 1 AND p.StockQuantity <= p.ReorderLevel
    ORDER BY DaysOfStockLeft ASC;
END
GO

-- usp_AddProductImage
CREATE OR ALTER PROCEDURE usp_AddProductImage
    @ProductId INT,
    @ImageUrl  NVARCHAR(500),
    @IsPrimary BIT = 0,
    @SortOrder INT = 0
AS
BEGIN
    SET NOCOUNT ON;
    IF @IsPrimary = 1
        UPDATE ProductImages SET IsPrimary = 0 WHERE ProductId = @ProductId;

    INSERT INTO ProductImages (ProductId, ImageUrl, IsPrimary, SortOrder)
    VALUES (@ProductId, @ImageUrl, @IsPrimary, @SortOrder);
    SELECT SCOPE_IDENTITY() AS ImageId;
END
GO

-- usp_DeleteProductImage
CREATE OR ALTER PROCEDURE usp_DeleteProductImage
    @ImageId INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM ProductImages WHERE ImageId = @ImageId;
END
GO

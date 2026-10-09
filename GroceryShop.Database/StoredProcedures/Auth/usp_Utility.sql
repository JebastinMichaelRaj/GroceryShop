-- ============================================================
-- Missing / Utility Stored Procedures
-- ============================================================
USE GroceryShopDB;
GO

-- usp_ToggleCoupon
CREATE OR ALTER PROCEDURE usp_ToggleCoupon
    @CouponId INT,
    @IsActive BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Coupons SET IsActive = @IsActive WHERE CouponId = @CouponId;
END
GO

-- usp_GetPendingReviews (all products, pending moderation)
CREATE OR ALTER PROCEDURE usp_GetPendingReviews
    @Page     INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT pr.ReviewId, pr.ProductId, pr.Rating, pr.Title, pr.Body,
           pr.IsApproved, pr.CreatedAt,
           c.FullName AS CustomerName,
           COUNT(*) OVER() AS TotalCount,
           0.0 AS AvgRating
    FROM ProductReviews pr
    INNER JOIN Customers c ON pr.CustomerId = c.CustomerId
    WHERE pr.IsApproved = 0 AND pr.IsHidden = 0
    ORDER BY pr.CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- usp_UpdateUserAvatar
CREATE OR ALTER PROCEDURE usp_UpdateUserAvatar
    @UserId    INT,
    @AvatarUrl NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Users SET AvatarUrl = @AvatarUrl, UpdatedAt = GETUTCDATE()
    WHERE UserId = @UserId;
END
GO

-- usp_GetAllRoles
CREATE OR ALTER PROCEDURE usp_GetAllRoles
AS
BEGIN
    SET NOCOUNT ON;
    SELECT RoleId, RoleName, Description, IsActive, CreatedAt FROM Roles ORDER BY RoleId;
END
GO

-- usp_CreateMenu
CREATE OR ALTER PROCEDURE usp_CreateMenu
    @ParentMenuId INT = NULL,
    @Title        NVARCHAR(100),
    @Icon         NVARCHAR(50) = NULL,
    @Url          NVARCHAR(200) = NULL,
    @Controller   NVARCHAR(100) = NULL,
    @Action       NVARCHAR(100) = NULL,
    @DisplayOrder INT = 0
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Menus (ParentMenuId, Title, Icon, Url, Controller, Action, DisplayOrder)
    VALUES (@ParentMenuId, @Title, @Icon, @Url, @Controller, @Action, @DisplayOrder);
    SELECT SCOPE_IDENTITY() AS MenuId;
END
GO

-- usp_UpdateMenu
CREATE OR ALTER PROCEDURE usp_UpdateMenu
    @MenuId       INT,
    @ParentMenuId INT = NULL,
    @Title        NVARCHAR(100),
    @Icon         NVARCHAR(50) = NULL,
    @Url          NVARCHAR(200) = NULL,
    @Controller   NVARCHAR(100) = NULL,
    @Action       NVARCHAR(100) = NULL,
    @DisplayOrder INT = 0,
    @IsActive     BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Menus
    SET ParentMenuId = @ParentMenuId, Title = @Title, Icon = @Icon,
        Url = @Url, Controller = @Controller, Action = @Action,
        DisplayOrder = @DisplayOrder, IsActive = @IsActive
    WHERE MenuId = @MenuId;
END
GO

-- usp_GetCustomers
CREATE OR ALTER PROCEDURE usp_GetCustomers
    @Search   NVARCHAR(200) = NULL,
    @Page     INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Offset INT = (@Page - 1) * @PageSize;
    SELECT c.CustomerId, c.FullName, c.Email, c.Phone, c.LoyaltyTier,
           c.LoyaltyPoints, c.CreatedAt,
           COUNT(o.OrderId) AS TotalOrders,
           ISNULL(SUM(o.TotalAmount), 0) AS TotalSpend,
           COUNT(*) OVER() AS TotalCount
    FROM Customers c
    LEFT JOIN Orders o ON c.CustomerId = o.CustomerId AND o.Status != 'Cancelled'
    WHERE (@Search IS NULL
           OR c.FullName LIKE '%' + @Search + '%'
           OR c.Email    LIKE '%' + @Search + '%'
           OR c.Phone    LIKE '%' + @Search + '%')
    GROUP BY c.CustomerId, c.FullName, c.Email, c.Phone,
             c.LoyaltyTier, c.LoyaltyPoints, c.CreatedAt
    ORDER BY c.CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- usp_GetUnits
CREATE OR ALTER PROCEDURE usp_GetUnits
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UnitId, Name, Symbol FROM Units ORDER BY Name;
END
GO

-- usp_CreateStaffProfile
CREATE OR ALTER PROCEDURE usp_CreateStaffProfile
    @UserId       INT,
    @EmployeeCode NVARCHAR(20),
    @Department   NVARCHAR(100) = NULL,
    @ShiftStart   TIME = NULL,
    @ShiftEnd     TIME = NULL,
    @JoinDate     DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM StaffProfiles WHERE UserId = @UserId)
    BEGIN
        RAISERROR('Staff profile already exists for this user.', 16, 1); RETURN;
    END
    INSERT INTO StaffProfiles (UserId, EmployeeCode, Department, ShiftStart, ShiftEnd, JoinDate)
    VALUES (@UserId, @EmployeeCode, @Department, @ShiftStart, @ShiftEnd, @JoinDate);
    SELECT SCOPE_IDENTITY() AS StaffId;
END
GO

-- usp_GetStaffProfiles
CREATE OR ALTER PROCEDURE usp_GetStaffProfiles
AS
BEGIN
    SET NOCOUNT ON;
    SELECT sp.StaffId, sp.UserId, sp.EmployeeCode, sp.Department,
           sp.ShiftStart, sp.ShiftEnd, sp.JoinDate, sp.IsOnDuty,
           u.FullName, u.Email, u.AvatarUrl
    FROM StaffProfiles sp
    INNER JOIN Users u ON sp.UserId = u.UserId
    WHERE u.IsActive = 1
    ORDER BY u.FullName;
END
GO

-- usp_GetLanguageResources
CREATE OR ALTER PROCEDURE usp_GetLanguageResources
    @LangCode NVARCHAR(10) = 'en'
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ResourceKey, ResourceValue
    FROM LanguageResources
    WHERE LangCode = @LangCode;
END
GO

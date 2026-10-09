-- ============================================================
-- Authentication & User Stored Procedures
-- ============================================================
USE GroceryShopDB;
GO

-- usp_GetUserByEmail
CREATE OR ALTER PROCEDURE usp_GetUserByEmail
    @Email NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.UserId, u.FullName, u.Email, u.PhoneNumber, u.PasswordHash,
           u.RoleId, r.RoleName, u.AvatarUrl, u.IsActive, u.IsEmailVerified,
           u.FailedLoginCount, u.LockoutEnd, u.LastLoginAt, u.LanguageCode
    FROM Users u
    INNER JOIN Roles r ON u.RoleId = r.RoleId
    WHERE u.Email = @Email;
END
GO

-- usp_GetUserById
CREATE OR ALTER PROCEDURE usp_GetUserById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.UserId, u.FullName, u.Email, u.PhoneNumber, u.PasswordHash,
           u.RoleId, r.RoleName, u.AvatarUrl, u.IsActive, u.IsEmailVerified,
           u.FailedLoginCount, u.LockoutEnd, u.LastLoginAt, u.LanguageCode
    FROM Users u
    INNER JOIN Roles r ON u.RoleId = r.RoleId
    WHERE u.UserId = @UserId;
END
GO

-- usp_UpdateLoginSuccess
CREATE OR ALTER PROCEDURE usp_UpdateLoginSuccess
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Users
    SET FailedLoginCount = 0,
        LockoutEnd = NULL,
        LastLoginAt = GETUTCDATE()
    WHERE UserId = @UserId;
END
GO

-- usp_UpdateLoginFailed
CREATE OR ALTER PROCEDURE usp_UpdateLoginFailed
    @UserId   INT,
    @MaxFails INT = 5
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @NewCount INT;
    UPDATE Users
    SET FailedLoginCount = FailedLoginCount + 1
    WHERE UserId = @UserId;

    SELECT @NewCount = FailedLoginCount FROM Users WHERE UserId = @UserId;

    IF @NewCount >= @MaxFails
    BEGIN
        UPDATE Users
        SET LockoutEnd = DATEADD(MINUTE, 30, GETUTCDATE())
        WHERE UserId = @UserId;
    END
END
GO

-- usp_SaveRefreshToken
CREATE OR ALTER PROCEDURE usp_SaveRefreshToken
    @UserId    INT,
    @Token     NVARCHAR(500),
    @ExpiresAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO RefreshTokens (UserId, Token, ExpiresAt)
    VALUES (@UserId, @Token, @ExpiresAt);
END
GO

-- usp_GetRefreshToken
CREATE OR ALTER PROCEDURE usp_GetRefreshToken
    @Token NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT rt.TokenId, rt.UserId, rt.Token, rt.ExpiresAt, rt.IsRevoked,
           u.RoleId, r.RoleName, u.FullName, u.Email
    FROM RefreshTokens rt
    INNER JOIN Users u ON rt.UserId = u.UserId
    INNER JOIN Roles r ON u.RoleId = r.RoleId
    WHERE rt.Token = @Token AND rt.IsRevoked = 0;
END
GO

-- usp_RevokeRefreshToken
CREATE OR ALTER PROCEDURE usp_RevokeRefreshToken
    @Token       NVARCHAR(500),
    @ReplacedBy  NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE RefreshTokens
    SET IsRevoked = 1, RevokedAt = GETUTCDATE(), ReplacedBy = @ReplacedBy
    WHERE Token = @Token;
END
GO

-- usp_CreateUser
CREATE OR ALTER PROCEDURE usp_CreateUser
    @FullName     NVARCHAR(150),
    @Email        NVARCHAR(200),
    @PhoneNumber  NVARCHAR(20),
    @PasswordHash NVARCHAR(500),
    @RoleId       INT,
    @CreatedBy    INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM Users WHERE Email = @Email)
    BEGIN
        RAISERROR('Email already exists.', 16, 1);
        RETURN;
    END

    INSERT INTO Users (FullName, Email, PhoneNumber, PasswordHash, RoleId, CreatedBy)
    VALUES (@FullName, @Email, @PhoneNumber, @PasswordHash, @RoleId, @CreatedBy);

    SELECT SCOPE_IDENTITY() AS UserId;

    -- Audit
   -- EXEC usp_WriteAuditLog 'Users', CAST(SCOPE_IDENTITY() AS NVARCHAR), 'INSERT',  NULL, NULL, @CreatedBy, NULL;
END
GO

-- usp_UpdateUser
CREATE OR ALTER PROCEDURE usp_UpdateUser
    @UserId      INT,
    @FullName    NVARCHAR(150),
    @PhoneNumber NVARCHAR(20),
    @RoleId      INT,
    @IsActive    BIT,
    @UpdatedBy   INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Users
    SET FullName    = @FullName,
        PhoneNumber = @PhoneNumber,
        RoleId      = @RoleId,
        IsActive    = @IsActive,
        UpdatedAt   = GETUTCDATE()
    WHERE UserId = @UserId;
END
GO

-- usp_ChangePassword
CREATE OR ALTER PROCEDURE usp_ChangePassword
    @UserId       INT,
    @PasswordHash NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Users
    SET PasswordHash = @PasswordHash, UpdatedAt = GETUTCDATE()
    WHERE UserId = @UserId;
END
GO

-- usp_GetAllUsers
CREATE OR ALTER PROCEDURE usp_GetAllUsers
    @RoleId   INT = NULL,
    @IsActive BIT = NULL,
    @Search   NVARCHAR(200) = NULL,
    @Page     INT = 1,
    @PageSize INT = 20
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT u.UserId, u.FullName, u.Email, u.PhoneNumber, u.AvatarUrl,
           u.IsActive, u.LastLoginAt, u.CreatedAt, r.RoleName, r.RoleId,
           COUNT(*) OVER() AS TotalCount
    FROM Users u
    INNER JOIN Roles r ON u.RoleId = r.RoleId
    WHERE (@RoleId IS NULL OR u.RoleId = @RoleId)
      AND (@IsActive IS NULL OR u.IsActive = @IsActive)
      AND (@Search IS NULL OR u.FullName LIKE '%' + @Search + '%'
           OR u.Email LIKE '%' + @Search + '%')
    ORDER BY u.CreatedAt DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- usp_DeleteUser (soft delete)
CREATE OR ALTER PROCEDURE usp_DeleteUser
    @UserId    INT,
    @DeletedBy INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Users SET IsActive = 0, UpdatedAt = GETUTCDATE()
    WHERE UserId = @UserId;
END
GO

-- usp_GetUserMenuPermissions
CREATE OR ALTER PROCEDURE usp_GetUserMenuPermissions
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT m.MenuId, m.ParentMenuId, m.Title, m.Icon, m.Url,
           m.Controller, m.Action, m.DisplayOrder,
           rmp.CanView, rmp.CanAdd, rmp.CanEdit, rmp.CanDelete
    FROM Users u
    INNER JOIN RoleMenuPermissions rmp ON u.RoleId = rmp.RoleId
    INNER JOIN Menus m ON rmp.MenuId = m.MenuId
    WHERE u.UserId = @UserId AND m.IsActive = 1 AND rmp.CanView = 1
    ORDER BY m.DisplayOrder;
END
GO

-- usp_WriteAuditLog
CREATE OR ALTER PROCEDURE usp_WriteAuditLog
    @TableName NVARCHAR(100),
    @RecordId  NVARCHAR(50),
    @Action    NVARCHAR(20),
    @OldValues NVARCHAR(MAX) = NULL,
    @NewValues NVARCHAR(MAX) = NULL,
    @ChangedBy INT = NULL,
    @IPAddress NVARCHAR(45) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO AuditLogs (TableName, RecordId, Action, OldValues, NewValues, ChangedBy, IPAddress)
    VALUES (@TableName, @RecordId, @Action, @OldValues, @NewValues, @ChangedBy, @IPAddress);
END
GO

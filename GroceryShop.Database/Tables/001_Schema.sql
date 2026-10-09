-- ============================================================
-- GroceryShop Management System — Complete Database Schema
-- SQL Server 2019+
-- ============================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'GroceryShopDB')
    CREATE DATABASE GroceryShopDB;
GO

USE GroceryShopDB;
GO

-- ============================================================
-- SECTION 1: AUTH & USERS
-- ============================================================

CREATE TABLE Roles (
    RoleId      INT IDENTITY(1,1) PRIMARY KEY,
    RoleName    NVARCHAR(50)  NOT NULL UNIQUE,
    Description NVARCHAR(200) NULL,
    IsActive    BIT           NOT NULL DEFAULT 1,
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE Users (
    UserId            INT IDENTITY(1,1) PRIMARY KEY,
    FullName          NVARCHAR(150) NOT NULL,
    Email             NVARCHAR(200) NOT NULL UNIQUE,
    PhoneNumber       NVARCHAR(20)  NULL,
    PasswordHash      NVARCHAR(500) NOT NULL,
    RoleId            INT           NOT NULL REFERENCES Roles(RoleId),
    AvatarUrl         NVARCHAR(500) NULL,
    IsActive          BIT           NOT NULL DEFAULT 1,
    IsEmailVerified   BIT           NOT NULL DEFAULT 0,
    FailedLoginCount  INT           NOT NULL DEFAULT 0,
    LockoutEnd        DATETIME2     NULL,
    LastLoginAt       DATETIME2     NULL,
    LanguageCode      NVARCHAR(10)  NOT NULL DEFAULT 'en',
    CreatedAt         DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt         DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy         INT           NULL
);

CREATE TABLE RefreshTokens (
    TokenId     INT IDENTITY(1,1) PRIMARY KEY,
    UserId      INT           NOT NULL REFERENCES Users(UserId),
    Token       NVARCHAR(500) NOT NULL UNIQUE,
    ExpiresAt   DATETIME2     NOT NULL,
    IsRevoked   BIT           NOT NULL DEFAULT 0,
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    RevokedAt   DATETIME2     NULL,
    ReplacedBy  NVARCHAR(500) NULL
);

CREATE TABLE StaffProfiles (
    StaffId         INT IDENTITY(1,1) PRIMARY KEY,
    UserId          INT           NOT NULL REFERENCES Users(UserId) UNIQUE,
    EmployeeCode    NVARCHAR(20)  NOT NULL UNIQUE,
    Department      NVARCHAR(100) NULL,
    ShiftStart      TIME          NULL,
    ShiftEnd        TIME          NULL,
    JoinDate        DATE          NULL,
    IsOnDuty        BIT           NOT NULL DEFAULT 0,
    Notes           NVARCHAR(500) NULL
);

-- ============================================================
-- SECTION 2: DYNAMIC MENUS & PERMISSIONS
-- ============================================================

CREATE TABLE Menus (
    MenuId       INT IDENTITY(1,1) PRIMARY KEY,
    ParentMenuId INT           NULL REFERENCES Menus(MenuId),
    Title        NVARCHAR(100) NOT NULL,
    Icon         NVARCHAR(50)  NULL,
    Url          NVARCHAR(200) NULL,
    Controller   NVARCHAR(100) NULL,
    Action       NVARCHAR(100) NULL,
    DisplayOrder INT           NOT NULL DEFAULT 0,
    IsActive     BIT           NOT NULL DEFAULT 1,
    CreatedAt    DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE RoleMenuPermissions (
    PermissionId INT IDENTITY(1,1) PRIMARY KEY,
    RoleId       INT NOT NULL REFERENCES Roles(RoleId),
    MenuId       INT NOT NULL REFERENCES Menus(MenuId),
    CanView      BIT NOT NULL DEFAULT 0,
    CanAdd       BIT NOT NULL DEFAULT 0,
    CanEdit      BIT NOT NULL DEFAULT 0,
    CanDelete    BIT NOT NULL DEFAULT 0,
    UNIQUE(RoleId, MenuId)
);

-- ============================================================
-- SECTION 3: PRODUCTS & CATEGORIES
-- ============================================================

CREATE TABLE Categories (
    CategoryId   INT IDENTITY(1,1) PRIMARY KEY,
    ParentId     INT           NULL REFERENCES Categories(CategoryId),
    Name         NVARCHAR(100) NOT NULL,
    Slug         NVARCHAR(100) NOT NULL UNIQUE,
    Description  NVARCHAR(500) NULL,
    ImageUrl     NVARCHAR(500) NULL,
    DisplayOrder INT           NOT NULL DEFAULT 0,
    IsActive     BIT           NOT NULL DEFAULT 1,
    CreatedAt    DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE Units (
    UnitId   INT IDENTITY(1,1) PRIMARY KEY,
    Name     NVARCHAR(50) NOT NULL UNIQUE,
    Symbol   NVARCHAR(10) NOT NULL
);

CREATE TABLE Products (
    ProductId          INT IDENTITY(1,1) PRIMARY KEY,
    CategoryId         INT             NOT NULL REFERENCES Categories(CategoryId),
    UnitId             INT             NOT NULL REFERENCES Units(UnitId),
    Name               NVARCHAR(200)   NOT NULL,
    Slug               NVARCHAR(200)   NOT NULL UNIQUE,
    SKU                NVARCHAR(50)    NOT NULL UNIQUE,
    Barcode            NVARCHAR(50)    NULL UNIQUE,
    Description        NVARCHAR(MAX)   NULL,
    CostPrice          DECIMAL(18,2)   NOT NULL DEFAULT 0,
    SellingPrice       DECIMAL(18,2)   NOT NULL,
    MRP                DECIMAL(18,2)   NULL,
    StockQuantity      DECIMAL(18,3)   NOT NULL DEFAULT 0,
    LowStockThreshold  DECIMAL(18,3)   NOT NULL DEFAULT 10,
    ReorderLevel       DECIMAL(18,3)   NOT NULL DEFAULT 20,
    IsActive           BIT             NOT NULL DEFAULT 1,
    IsFeatured         BIT             NOT NULL DEFAULT 0,
    Weight             DECIMAL(10,3)   NULL,
    TaxPercent         DECIMAL(5,2)    NOT NULL DEFAULT 0,
    CreatedAt          DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt          DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy          INT             NULL REFERENCES Users(UserId)
);

CREATE INDEX IX_Products_CategoryId ON Products(CategoryId);
CREATE INDEX IX_Products_Barcode ON Products(Barcode);
CREATE INDEX IX_Products_SKU ON Products(SKU);

CREATE TABLE ProductImages (
    ImageId    INT IDENTITY(1,1) PRIMARY KEY,
    ProductId  INT           NOT NULL REFERENCES Products(ProductId) ON DELETE CASCADE,
    ImageUrl   NVARCHAR(500) NOT NULL,
    IsPrimary  BIT           NOT NULL DEFAULT 0,
    SortOrder  INT           NOT NULL DEFAULT 0
);

CREATE TABLE PricingRules (
    RuleId      INT IDENTITY(1,1) PRIMARY KEY,
    ProductId   INT           NULL REFERENCES Products(ProductId),
    CategoryId  INT           NULL REFERENCES Categories(CategoryId),
    RuleType    NVARCHAR(50)  NOT NULL, -- 'BulkDiscount','TimePromo','LoyaltyTier'
    MinQuantity DECIMAL(18,3) NULL,
    MaxQuantity DECIMAL(18,3) NULL,
    DiscountPct DECIMAL(5,2)  NULL,
    FixedPrice  DECIMAL(18,2) NULL,
    LoyaltyTier NVARCHAR(20)  NULL,
    StartDate   DATETIME2     NULL,
    EndDate     DATETIME2     NULL,
    IsActive    BIT           NOT NULL DEFAULT 1
);

-- ============================================================
-- SECTION 4: CUSTOMERS & ORDERS
-- ============================================================

CREATE TABLE Customers (
    CustomerId   INT IDENTITY(1,1) PRIMARY KEY,
    UserId       INT           NULL REFERENCES Users(UserId),
    FullName     NVARCHAR(150) NOT NULL,
    Email        NVARCHAR(200) NULL,
    Phone        NVARCHAR(20)  NULL,
    LoyaltyTier  NVARCHAR(20)  NOT NULL DEFAULT 'Standard', -- Standard, Silver, Gold, Platinum
    LoyaltyPoints INT          NOT NULL DEFAULT 0,
    CreatedAt    DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE Addresses (
    AddressId   INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId  INT           NOT NULL REFERENCES Customers(CustomerId),
    Label       NVARCHAR(50)  NULL,
    Line1       NVARCHAR(200) NOT NULL,
    Line2       NVARCHAR(200) NULL,
    City        NVARCHAR(100) NOT NULL,
    State       NVARCHAR(100) NULL,
    PostalCode  NVARCHAR(20)  NULL,
    Country     NVARCHAR(100) NOT NULL DEFAULT 'India',
    IsDefault   BIT           NOT NULL DEFAULT 0
);

CREATE TABLE Coupons (
    CouponId        INT IDENTITY(1,1) PRIMARY KEY,
    Code            NVARCHAR(50)  NOT NULL UNIQUE,
    Description     NVARCHAR(200) NULL,
    CouponType      NVARCHAR(30)  NOT NULL, -- 'Percentage','Fixed','FreeDelivery','BOGO'
    DiscountValue   DECIMAL(18,2) NOT NULL DEFAULT 0,
    MinOrderAmount  DECIMAL(18,2) NOT NULL DEFAULT 0,
    MaxDiscount     DECIMAL(18,2) NULL,
    UsageLimitTotal INT           NULL,
    UsageLimitUser  INT           NULL,
    UsedCount       INT           NOT NULL DEFAULT 0,
    StartDate       DATETIME2     NOT NULL,
    EndDate         DATETIME2     NOT NULL,
    IsActive        BIT           NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE Orders (
    OrderId          INT IDENTITY(1,1) PRIMARY KEY,
    OrderNumber      NVARCHAR(20)  NOT NULL UNIQUE,
    CustomerId       INT           NOT NULL REFERENCES Customers(CustomerId),
    AddressId        INT           NULL REFERENCES Addresses(AddressId),
    CouponId         INT           NULL REFERENCES Coupons(CouponId),
    Status           NVARCHAR(30)  NOT NULL DEFAULT 'Pending',
    -- Pending,Confirmed,Packed,Dispatched,Delivered,Cancelled
    SubTotal         DECIMAL(18,2) NOT NULL DEFAULT 0,
    DiscountAmount   DECIMAL(18,2) NOT NULL DEFAULT 0,
    DeliveryCharge   DECIMAL(18,2) NOT NULL DEFAULT 0,
    TaxAmount        DECIMAL(18,2) NOT NULL DEFAULT 0,
    TotalAmount      DECIMAL(18,2) NOT NULL DEFAULT 0,
    PaymentMethod    NVARCHAR(30)  NULL,
    PaymentStatus    NVARCHAR(20)  NOT NULL DEFAULT 'Pending',
    Notes            NVARCHAR(500) NULL,
    AssignedStaffId  INT           NULL REFERENCES StaffProfiles(StaffId),
    DeliveredAt      DATETIME2     NULL,
    ExpectedDelivery DATETIME2     NULL,
    CreatedAt        DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt        DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    CreatedBy        INT           NULL REFERENCES Users(UserId)
);

CREATE INDEX IX_Orders_Status ON Orders(Status);
CREATE INDEX IX_Orders_CustomerId ON Orders(CustomerId);
CREATE INDEX IX_Orders_CreatedAt ON Orders(CreatedAt);

CREATE TABLE OrderItems (
    OrderItemId  INT IDENTITY(1,1) PRIMARY KEY,
    OrderId      INT           NOT NULL REFERENCES Orders(OrderId) ON DELETE CASCADE,
    ProductId    INT           NOT NULL REFERENCES Products(ProductId),
    Quantity     DECIMAL(18,3) NOT NULL,
    UnitPrice    DECIMAL(18,2) NOT NULL,
    DiscountPct  DECIMAL(5,2)  NOT NULL DEFAULT 0,
    TaxPct       DECIMAL(5,2)  NOT NULL DEFAULT 0,
    LineTotal    DECIMAL(18,2) NOT NULL
);

CREATE TABLE OrderStatusHistory (
    HistoryId   INT IDENTITY(1,1) PRIMARY KEY,
    OrderId     INT           NOT NULL REFERENCES Orders(OrderId),
    OldStatus   NVARCHAR(30)  NULL,
    NewStatus   NVARCHAR(30)  NOT NULL,
    Note        NVARCHAR(300) NULL,
    ChangedBy   INT           NULL REFERENCES Users(UserId),
    ChangedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE CouponUsages (
    UsageId    INT IDENTITY(1,1) PRIMARY KEY,
    CouponId   INT       NOT NULL REFERENCES Coupons(CouponId),
    OrderId    INT       NOT NULL REFERENCES Orders(OrderId),
    UserId     INT       NULL REFERENCES Users(UserId),
    UsedAt     DATETIME2 NOT NULL DEFAULT GETUTCDATE()
);

-- ============================================================
-- SECTION 5: FEEDBACK & NOTIFICATIONS
-- ============================================================

CREATE TABLE ProductReviews (
    ReviewId     INT IDENTITY(1,1) PRIMARY KEY,
    ProductId    INT           NOT NULL REFERENCES Products(ProductId),
    CustomerId   INT           NOT NULL REFERENCES Customers(CustomerId),
    Rating       TINYINT       NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Title        NVARCHAR(200) NULL,
    Body         NVARCHAR(MAX) NULL,
    IsApproved   BIT           NOT NULL DEFAULT 0,
    IsHidden     BIT           NOT NULL DEFAULT 0,
    CreatedAt    DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE Notifications (
    NotificationId INT IDENTITY(1,1) PRIMARY KEY,
    UserId         INT           NOT NULL REFERENCES Users(UserId),
    Title          NVARCHAR(200) NOT NULL,
    Message        NVARCHAR(500) NOT NULL,
    Type           NVARCHAR(30)  NOT NULL DEFAULT 'Info', -- Info,Warning,Error,Success
    IsRead         BIT           NOT NULL DEFAULT 0,
    ActionUrl      NVARCHAR(300) NULL,
    CreatedAt      DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    ReadAt         DATETIME2     NULL
);

CREATE INDEX IX_Notifications_UserId ON Notifications(UserId, IsRead);

-- ============================================================
-- SECTION 6: SETTINGS & SYSTEM
-- ============================================================

CREATE TABLE StoreSettings (
    SettingId    INT IDENTITY(1,1) PRIMARY KEY,
    SettingKey   NVARCHAR(100) NOT NULL UNIQUE,
    SettingValue NVARCHAR(MAX) NULL,
    DataType     NVARCHAR(20)  NOT NULL DEFAULT 'String', -- String,Int,Bool,Json
    Category     NVARCHAR(50)  NOT NULL DEFAULT 'General',
    Label        NVARCHAR(200) NOT NULL,
    IsPublic     BIT           NOT NULL DEFAULT 0,
    UpdatedAt    DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UpdatedBy    INT           NULL REFERENCES Users(UserId)
);

CREATE TABLE LanguageResources (
    ResourceId   INT IDENTITY(1,1) PRIMARY KEY,
    LangCode     NVARCHAR(10)  NOT NULL,
    ResourceKey  NVARCHAR(200) NOT NULL,
    ResourceValue NVARCHAR(MAX) NOT NULL,
    UNIQUE(LangCode, ResourceKey)
);

-- ============================================================
-- SECTION 7: AUDIT TRAIL
-- ============================================================

CREATE TABLE AuditLogs (
    AuditId       BIGINT IDENTITY(1,1) PRIMARY KEY,
    TableName     NVARCHAR(100) NOT NULL,
    RecordId      NVARCHAR(50)  NOT NULL,
    Action        NVARCHAR(20)  NOT NULL, -- INSERT,UPDATE,DELETE
    OldValues     NVARCHAR(MAX) NULL,
    NewValues     NVARCHAR(MAX) NULL,
    ChangedBy     INT           NULL REFERENCES Users(UserId),
    ChangedAt     DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    IPAddress     NVARCHAR(45)  NULL
);

CREATE INDEX IX_AuditLogs_TableRecord ON AuditLogs(TableName, RecordId);
CREATE INDEX IX_AuditLogs_ChangedAt ON AuditLogs(ChangedAt);

-- ============================================================
-- SECTION 8: STOCK & REORDER
-- ============================================================

CREATE TABLE StockMovements (
    MovementId   INT IDENTITY(1,1) PRIMARY KEY,
    ProductId    INT           NOT NULL REFERENCES Products(ProductId),
    MovementType NVARCHAR(30)  NOT NULL, -- 'StockIn','StockOut','Adjustment','Return'
    Quantity     DECIMAL(18,3) NOT NULL,
    Reference    NVARCHAR(100) NULL, -- OrderNumber or PO Number
    Notes        NVARCHAR(300) NULL,
    MovedBy      INT           NULL REFERENCES Users(UserId),
    MovedAt      DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

CREATE TABLE ReorderSuggestions (
    SuggestionId     INT IDENTITY(1,1) PRIMARY KEY,
    ProductId        INT           NOT NULL REFERENCES Products(ProductId),
    CurrentStock     DECIMAL(18,3) NOT NULL,
    AvgDailySales    DECIMAL(18,3) NOT NULL,
    SuggestedQty     DECIMAL(18,3) NOT NULL,
    DaysOfStockLeft  INT           NOT NULL,
    GeneratedAt      DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    IsActedOn        BIT           NOT NULL DEFAULT 0
);
GO

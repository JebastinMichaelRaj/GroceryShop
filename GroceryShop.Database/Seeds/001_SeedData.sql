-- ============================================================
-- Seed Data — GroceryShop Management System
-- ============================================================
USE GroceryShopDB;
GO

-- Sequence for order numbers (SQL Server 2012+)
IF NOT EXISTS (SELECT 1 FROM sys.sequences WHERE name = 'TEMP_SEQ')
    CREATE SEQUENCE TEMP_SEQ START WITH 1 INCREMENT BY 1;
GO

-- ============================================================
-- Roles
-- ============================================================
SET IDENTITY_INSERT Roles ON;
INSERT INTO Roles (RoleId, RoleName, Description, IsActive) VALUES
(1, 'SuperAdmin', 'Full system access', 1),
(2, 'Admin',      'Store management access', 1),
(3, 'Staff',      'Operations staff', 1),
(4, 'User',       'Customer account', 1);
SET IDENTITY_INSERT Roles OFF;
GO

-- ============================================================
-- Users (SuperAdmin — password: Admin@123)
-- BCrypt hash of "Admin@123"
-- ============================================================
SET IDENTITY_INSERT Users ON;
INSERT INTO Users (UserId, FullName, Email, PhoneNumber, PasswordHash, RoleId, IsActive, IsEmailVerified) VALUES
(1, 'Super Admin',    'superadmin@groceryshop.com', '9999999999',
 '$2a$11$K7eFxR2yQzT8mN9pL1vDwuXbqA5sG3hY0cJ6nP4iM8oR7tF2eU0eO', 1, 1, 1),
(2, 'Store Admin',    'admin@groceryshop.com',      '9888888888',
 '$2a$11$K7eFxR2yQzT8mN9pL1vDwuXbqA5sG3hY0cJ6nP4iM8oR7tF2eU0eO', 2, 1, 1),
(3, 'John Staff',     'staff@groceryshop.com',      '9777777777',
 '$2a$11$K7eFxR2yQzT8mN9pL1vDwuXbqA5sG3hY0cJ6nP4iM8oR7tF2eU0eO', 3, 1, 1),
(4, 'Alice Customer', 'alice@example.com',           '9666666666',
 '$2a$11$K7eFxR2yQzT8mN9pL1vDwuXbqA5sG3hY0cJ6nP4iM8oR7tF2eU0eO', 4, 1, 1);
SET IDENTITY_INSERT Users OFF;
GO

-- ============================================================
-- Staff Profiles
-- ============================================================
INSERT INTO StaffProfiles (UserId, EmployeeCode, Department, ShiftStart, ShiftEnd, JoinDate) VALUES
(3, 'EMP001', 'Delivery', '09:00', '18:00', '2024-01-15');
GO

-- ============================================================
-- Customers
-- ============================================================
INSERT INTO Customers (UserId, FullName, Email, Phone, LoyaltyTier) VALUES
(4, 'Alice Customer', 'alice@example.com', '9666666666', 'Silver');
GO

-- ============================================================
-- Menus
-- ============================================================
SET IDENTITY_INSERT Menus ON;
INSERT INTO Menus (MenuId, ParentMenuId, Title, Icon, Url, Controller, Action, DisplayOrder) VALUES
(1,  NULL, 'Dashboard',    'bi-speedometer2',   '/dashboard',         'Dashboard',    'Index',    1),
(2,  NULL, 'Catalog',      'bi-grid',           NULL,                  NULL,           NULL,       2),
(3,  2,    'Products',     'bi-box-seam',       '/products',          'Products',     'Index',    3),
(4,  2,    'Categories',   'bi-tag',            '/categories',        'Categories',   'Index',    4),
(5,  NULL, 'Orders',       'bi-bag',            '/orders',            'Orders',       'Index',    5),
(6,  NULL, 'Customers',    'bi-people',         '/customers',         'Customers',    'Index',    6),
(7,  NULL, 'Staff',        'bi-person-badge',   '/staff',             'Staff',        'Index',    7),
(8,  NULL, 'Promotions',   'bi-percent',        NULL,                  NULL,           NULL,       8),
(9,  8,    'Coupons',      'bi-ticket-perforated','/coupons',         'Coupons',      'Index',    9),
(10, 8,    'Pricing Rules','bi-currency-rupee', '/pricing-rules',     'PricingRules', 'Index',   10),
(11, NULL, 'Reports',      'bi-bar-chart',      NULL,                  NULL,           NULL,      11),
(12, 11,   'Sales Report', 'bi-graph-up',       '/reports/sales',     'Reports',      'Sales',   12),
(13, 11,   'Inventory',    'bi-clipboard-data', '/reports/inventory', 'Reports',      'Inventory',13),
(14, 11,   'Staff Report', 'bi-person-lines-fill','/reports/staff',   'Reports',      'Staff',   14),
(15, NULL, 'Feedback',     'bi-chat-dots',      '/feedback',          'Feedback',     'Index',   15),
(16, NULL, 'Settings',     'bi-gear',           '/settings',          'Settings',     'Index',   16),
(17, 16,   'Menus',        'bi-list',           '/menus',             'Menus',        'Index',   17),
(18, 16,   'Permissions',  'bi-shield-check',   '/permissions',       'Permissions',  'Index',   18),
(19, NULL, 'Audit Trail',  'bi-clock-history',  '/audit',             'Audit',        'Index',   19),
(20, NULL, 'Users',        'bi-person-gear',    '/users',             'Users',        'Index',   20);
SET IDENTITY_INSERT Menus OFF;
GO

-- ============================================================
-- Role-Menu Permissions
-- SuperAdmin gets everything
-- ============================================================
INSERT INTO RoleMenuPermissions (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete)
SELECT 1, MenuId, 1, 1, 1, 1 FROM Menus; -- SuperAdmin: all

-- Admin: most things, no system settings
INSERT INTO RoleMenuPermissions (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete)
SELECT 2, MenuId, 1, 1, 1, CASE WHEN MenuId IN (16,17,18,19,20) THEN 0 ELSE 1 END
FROM Menus WHERE MenuId NOT IN (19, 20);

-- Staff: dashboard, orders, products view only
INSERT INTO RoleMenuPermissions (RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete)
VALUES
(3, 1,  1, 0, 0, 0),  -- Dashboard
(3, 3,  1, 0, 0, 0),  -- Products
(3, 5,  1, 0, 1, 0),  -- Orders (can update status)
(3, 15, 1, 0, 1, 0);  -- Feedback
GO

-- ============================================================
-- Units
-- ============================================================
INSERT INTO Units (Name, Symbol) VALUES
('Kilogram', 'kg'), ('Gram', 'g'), ('Litre', 'L'), ('Millilitre', 'ml'),
('Piece', 'pcs'), ('Dozen', 'doz'), ('Pack', 'pack'), ('Box', 'box');
GO

-- ============================================================
-- Categories
-- ============================================================
SET IDENTITY_INSERT Categories ON;
INSERT INTO Categories (CategoryId, ParentId, Name, Slug, Description, DisplayOrder) VALUES
(1,  NULL, 'Fruits & Vegetables', 'fruits-vegetables', 'Fresh produce', 1),
(2,  1,    'Fruits',              'fruits',            'Fresh fruits',  2),
(3,  1,    'Vegetables',          'vegetables',        'Fresh veggies', 3),
(4,  NULL, 'Dairy & Eggs',        'dairy-eggs',        'Dairy products and eggs', 4),
(5,  NULL, 'Beverages',           'beverages',         'Drinks and beverages', 5),
(6,  5,    'Cold Drinks',         'cold-drinks',       'Soft drinks', 6),
(7,  5,    'Juices',              'juices',            'Fruit juices', 7),
(8,  NULL, 'Snacks',              'snacks',            'Chips and snacks', 8),
(9,  NULL, 'Grains & Staples',    'grains-staples',    'Rice, wheat, pulses', 9),
(10, NULL, 'Personal Care',       'personal-care',     'Hygiene products', 10);
SET IDENTITY_INSERT Categories OFF;
GO

-- ============================================================
-- Products
-- ============================================================
SET IDENTITY_INSERT Products ON;
INSERT INTO Products (ProductId, CategoryId, UnitId, Name, Slug, SKU, Barcode,
    Description, CostPrice, SellingPrice, MRP, StockQuantity, LowStockThreshold,
    ReorderLevel, TaxPercent, IsFeatured, CreatedBy) VALUES
(1,  2,  1, 'Fresh Bananas',     'fresh-bananas',      'PRD001', '8901234567890',
     'Ripe yellow bananas', 25, 45, 50, 150, 20, 40, 0, 1, 1),
(2,  2,  1, 'Red Apples',        'red-apples',         'PRD002', '8901234567891',
     'Fresh red apples from Himachal', 80, 120, 140, 80, 15, 30, 0, 1, 1),
(3,  3,  1, 'Tomatoes',          'tomatoes',           'PRD003', '8901234567892',
     'Farm fresh tomatoes', 20, 35, 40, 200, 25, 50, 0, 0, 1),
(4,  3,  1, 'Onions',            'onions',             'PRD004', '8901234567893',
     'Red onions', 18, 30, 35, 300, 30, 60, 0, 0, 1),
(5,  3,  1, 'Potatoes',          'potatoes',           'PRD005', '8901234567894',
     'Fresh potatoes', 15, 25, 30, 500, 50, 100, 0, 0, 1),
(6,  4,  5, 'Full Cream Milk',   'full-cream-milk',    'PRD006', '8901234567895',
     'Fresh full cream milk 1L', 50, 65, 70, 100, 20, 40, 5, 1, 1),
(7,  4,  5, 'Amul Butter',       'amul-butter',        'PRD007', '8901234567896',
     'Amul unsalted butter 500g', 110, 135, 145, 60, 10, 25, 12, 0, 1),
(8,  4,  7, 'Eggs Tray',         'eggs-tray',          'PRD008', '8901234567897',
     '30 brown eggs tray', 140, 175, 190, 45, 8, 20, 0, 1, 1),
(9,  6,  3, 'Coca Cola 2L',      'coca-cola-2l',       'PRD009', '8901234567898',
     'Coca Cola 2 litre bottle', 65, 85, 90, 120, 20, 40, 18, 0, 1),
(10, 8,  7, 'Lays Classic',      'lays-classic',       'PRD010', '8901234567899',
     'Lays potato chips classic salted', 20, 30, 35, 200, 30, 60, 12, 0, 1),
(11, 9,  1, 'Basmati Rice 5kg',  'basmati-rice-5kg',   'PRD011', '8901234567900',
     'Premium aged basmati rice 5kg', 350, 450, 490, 80, 10, 25, 5, 1, 1),
(12, 9,  1, 'Toor Dal 1kg',      'toor-dal-1kg',       'PRD012', '8901234567901',
     'Premium toor dal 1kg', 90, 115, 125, 120, 15, 30, 5, 0, 1);
SET IDENTITY_INSERT Products OFF;
GO

-- Add stock movement for initial stock
INSERT INTO StockMovements (ProductId, MovementType, Quantity, Reference, MovedBy)
SELECT ProductId, 'StockIn', StockQuantity, 'Initial Stock', 1
FROM Products;
GO

-- ============================================================
-- Coupons
-- ============================================================
INSERT INTO Coupons (Code, Description, CouponType, DiscountValue, MinOrderAmount,
    MaxDiscount, UsageLimitTotal, StartDate, EndDate) VALUES
('WELCOME10', 'Welcome discount 10%', 'Percentage', 10, 200, 100, NULL,
 GETUTCDATE(), DATEADD(YEAR, 1, GETUTCDATE())),
('FLAT50',    'Flat Rs.50 off',       'Fixed', 50, 300, NULL, 500,
 GETUTCDATE(), DATEADD(MONTH, 6, GETUTCDATE())),
('FREEDEL',   'Free delivery',        'FreeDelivery', 0, 150, NULL, NULL,
 GETUTCDATE(), DATEADD(MONTH, 3, GETUTCDATE()));
GO

-- ============================================================
-- Store Settings
-- ============================================================
INSERT INTO StoreSettings (SettingKey, SettingValue, DataType, Category, Label, IsPublic) VALUES
('store.name',            'FreshMart Grocery',    'String',  'General',  'Store Name', 1),
('store.tagline',         'Fresh. Local. Yours.',  'String',  'General',  'Tagline', 1),
('store.address',         '42, Market Street, Chennai, Tamil Nadu 600001', 'String', 'General', 'Address', 1),
('store.phone',           '+91 44 1234 5678',      'String',  'General',  'Phone', 1),
('store.email',           'info@freshmart.com',    'String',  'General',  'Email', 1),
('store.currency',        'INR',                   'String',  'General',  'Currency', 1),
('store.currencySymbol',  '₹',                     'String',  'General',  'Currency Symbol', 1),
('store.taxRate',         '5',                     'Int',     'General',  'Default Tax Rate %', 0),
('store.deliveryCharge',  '50',                    'Int',     'Orders',   'Default Delivery Charge', 0),
('store.freeDeliveryMin', '500',                   'Int',     'Orders',   'Min Amount for Free Delivery', 1),
('system.maintenanceMode','false',                 'Bool',    'System',   'Maintenance Mode', 0),
('system.sessionTimeout', '60',                    'Int',     'System',   'Session Timeout (minutes)', 0),
('system.maxLoginAttempts','5',                    'Int',     'System',   'Max Failed Login Attempts', 0),
('smtp.host',             'smtp.gmail.com',        'String',  'Email',    'SMTP Host', 0),
('smtp.port',             '587',                   'Int',     'Email',    'SMTP Port', 0),
('smtp.username',         '',                      'String',  'Email',    'SMTP Username', 0),
('smtp.password',         '',                      'String',  'Email',    'SMTP Password', 0),
('smtp.fromEmail',        'noreply@freshmart.com', 'String',  'Email',    'From Email', 0);
GO

-- ============================================================
-- Language Resources (English)
-- ============================================================
INSERT INTO LanguageResources (LangCode, ResourceKey, ResourceValue) VALUES
('en', 'app.title',        'FreshMart Grocery'),
('en', 'nav.dashboard',    'Dashboard'),
('en', 'nav.products',     'Products'),
('en', 'nav.orders',       'Orders'),
('en', 'nav.customers',    'Customers'),
('en', 'nav.reports',      'Reports'),
('en', 'nav.settings',     'Settings'),
('en', 'btn.save',         'Save'),
('en', 'btn.cancel',       'Cancel'),
('en', 'btn.delete',       'Delete'),
('en', 'btn.edit',         'Edit'),
('en', 'btn.add',          'Add New'),
('en', 'msg.saved',        'Saved successfully'),
('en', 'msg.deleted',      'Deleted successfully'),
('en', 'msg.error',        'An error occurred. Please try again.');
GO

PRINT 'Seed data inserted successfully.';
GO

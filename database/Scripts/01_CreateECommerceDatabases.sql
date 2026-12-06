
/*
    PROJECT: E-Commerce Microservices
    DAY 1: Database Creation
    DATABASE ARCHITECTURE: Database per Microservice

    Databases:
    1. IdentityDB
    2. ProductDB
    3. CartDB
    4. OrderDB
    5. PaymentDB
    6. InventoryDB
*/

------------------------------------------------
-- 1. IDENTITY DATABASE
------------------------------------------------

IF DB_ID('IdentityDB') IS NULL
    CREATE DATABASE IdentityDB;
GO

USE IdentityDB;
GO

CREATE TABLE Roles
(
    RoleId INT IDENTITY(1,1) PRIMARY KEY,
    RoleName NVARCHAR(50) NOT NULL UNIQUE
);
GO

CREATE TABLE Users
(
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    RoleId INT NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT FK_Users_Roles
        FOREIGN KEY (RoleId)
        REFERENCES Roles(RoleId)
);
GO

INSERT INTO Roles (RoleName)
VALUES ('Admin'), ('Customer');
GO

------------------------------------------------
-- 2. PRODUCT DATABASE
------------------------------------------------

IF DB_ID('ProductDB') IS NULL
    CREATE DATABASE ProductDB;
GO

USE ProductDB;
GO

CREATE TABLE Categories
(
    CategoryId INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(500) NULL
);
GO

CREATE TABLE Products
(
    ProductId INT IDENTITY(1,1) PRIMARY KEY,
    ProductName NVARCHAR(150) NOT NULL,
    Description NVARCHAR(1000) NULL,
    Price DECIMAL(18,2) NOT NULL,
    CategoryId INT NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT CK_Products_Price
        CHECK (Price >= 0),

    CONSTRAINT FK_Products_Categories
        FOREIGN KEY (CategoryId)
        REFERENCES Categories(CategoryId)
);
GO

------------------------------------------------
-- 3. CART DATABASE
------------------------------------------------

IF DB_ID('CartDB') IS NULL
    CREATE DATABASE CartDB;
GO

USE CartDB;
GO

CREATE TABLE Carts
(
    CartId INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL UNIQUE,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE CartItems
(
    CartItemId INT IDENTITY(1,1) PRIMARY KEY,
    CartId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    AddedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT CK_CartItems_Quantity
        CHECK (Quantity > 0),

    CONSTRAINT UQ_CartItems_Cart_Product
        UNIQUE (CartId, ProductId),

    CONSTRAINT FK_CartItems_Carts
        FOREIGN KEY (CartId)
        REFERENCES Carts(CartId)
        ON DELETE CASCADE
);
GO

------------------------------------------------
-- 4. ORDER DATABASE
------------------------------------------------

IF DB_ID('OrderDB') IS NULL
    CREATE DATABASE OrderDB;
GO

USE OrderDB;
GO

CREATE TABLE Orders
(
    OrderId INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    OrderDate DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    TotalAmount DECIMAL(18,2) NOT NULL,
    OrderStatus NVARCHAR(30) NOT NULL DEFAULT 'Pending',

    CONSTRAINT CK_Orders_TotalAmount
        CHECK (TotalAmount >= 0),

    CONSTRAINT CK_Orders_Status
        CHECK (OrderStatus IN
        ('Pending', 'Confirmed', 'Shipped',
         'Delivered', 'Cancelled'))
);
GO

CREATE TABLE OrderItems
(
    OrderItemId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,

    CONSTRAINT CK_OrderItems_Quantity
        CHECK (Quantity > 0),

    CONSTRAINT CK_OrderItems_UnitPrice
        CHECK (UnitPrice >= 0),

    CONSTRAINT FK_OrderItems_Orders
        FOREIGN KEY (OrderId)
        REFERENCES Orders(OrderId)
        ON DELETE CASCADE
);
GO

------------------------------------------------
-- 5. PAYMENT DATABASE
------------------------------------------------

IF DB_ID('PaymentDB') IS NULL
    CREATE DATABASE PaymentDB;
GO

USE PaymentDB;
GO

CREATE TABLE Payments
(
    PaymentId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    PaymentMethod NVARCHAR(50) NOT NULL,
    PaymentStatus NVARCHAR(30) NOT NULL DEFAULT 'Pending',
    TransactionReference NVARCHAR(100) NULL UNIQUE,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT CK_Payments_Amount
        CHECK (Amount >= 0),

    CONSTRAINT CK_Payments_Status
        CHECK (PaymentStatus IN
        ('Pending', 'Success', 'Failed', 'Refunded'))
);
GO

------------------------------------------------
-- 6. INVENTORY DATABASE
------------------------------------------------

IF DB_ID('InventoryDB') IS NULL
    CREATE DATABASE InventoryDB;
GO

USE InventoryDB;
GO

CREATE TABLE Inventory
(
    InventoryId INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL UNIQUE,
    AvailableQuantity INT NOT NULL DEFAULT 0,
    ReservedQuantity INT NOT NULL DEFAULT 0,
    UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT CK_Inventory_Available
        CHECK (AvailableQuantity >= 0),

    CONSTRAINT CK_Inventory_Reserved
        CHECK (ReservedQuantity >= 0)
);
GO

------------------------------------------------
-- DATABASE CREATION COMPLETED
------------------------------------------------

PRINT 'All E-Commerce databases and tables created successfully!';
GO
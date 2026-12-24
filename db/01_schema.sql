-- ShopBill demo database. Safe to run more than once.
IF DB_ID('ShopBillDb') IS NULL
    CREATE DATABASE ShopBillDb;
GO

USE ShopBillDb;
GO

IF OBJECT_ID('dbo.Users') IS NULL
CREATE TABLE dbo.Users
(
    Id           INT IDENTITY PRIMARY KEY,
    UserName     NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_UserName UNIQUE,
    PasswordHash NVARCHAR(400) NOT NULL,
    Role         NVARCHAR(10)  NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN ('Admin', 'Staff'))
);
GO

IF OBJECT_ID('dbo.Products') IS NULL
CREATE TABLE dbo.Products
(
    Id       INT IDENTITY PRIMARY KEY,
    Sku      NVARCHAR(30)  NOT NULL CONSTRAINT UQ_Products_Sku UNIQUE,
    Name     NVARCHAR(150) NOT NULL,
    Price    DECIMAL(18,2) NOT NULL CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    GstRate  DECIMAL(5,2)  NOT NULL CONSTRAINT CK_Products_Gst CHECK (GstRate BETWEEN 0 AND 100),
    StockQty INT           NOT NULL CONSTRAINT CK_Products_Stock CHECK (StockQty >= 0),
    IsActive BIT           NOT NULL CONSTRAINT DF_Products_IsActive DEFAULT 1
);
GO

IF OBJECT_ID('dbo.Customers') IS NULL
CREATE TABLE dbo.Customers
(
    Id       INT IDENTITY PRIMARY KEY,
    Name     NVARCHAR(150) NOT NULL,
    Phone    NVARCHAR(20)  NULL,
    Email    NVARCHAR(150) NULL,
    Gstin    NVARCHAR(15)  NULL,
    IsActive BIT           NOT NULL CONSTRAINT DF_Customers_IsActive DEFAULT 1
);
GO

-- Invoices. Run after 01_schema.sql. Safe to run more than once.
USE ShopBillDb;
GO

IF OBJECT_ID('dbo.Invoices') IS NULL
CREATE TABLE dbo.Invoices
(
    Id         INT IDENTITY PRIMARY KEY,
    InvoiceNo  AS ('INV-' + RIGHT('000000' + CAST(Id AS VARCHAR(10)), 6)),
    CustomerId INT           NOT NULL CONSTRAINT FK_Invoices_Customers REFERENCES dbo.Customers (Id),
    CreatedAt  DATETIME2(0)  NOT NULL CONSTRAINT DF_Invoices_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy  NVARCHAR(50)  NOT NULL,
    SubTotal   DECIMAL(18,2) NOT NULL,
    TaxTotal   DECIMAL(18,2) NOT NULL,
    GrandTotal AS (SubTotal + TaxTotal)
);
GO

-- Name, price and GST rate are copied so that later product edits do not change old invoices.
IF OBJECT_ID('dbo.InvoiceItems') IS NULL
CREATE TABLE dbo.InvoiceItems
(
    Id          INT IDENTITY PRIMARY KEY,
    InvoiceId   INT           NOT NULL CONSTRAINT FK_InvoiceItems_Invoices REFERENCES dbo.Invoices (Id),
    ProductId   INT           NOT NULL CONSTRAINT FK_InvoiceItems_Products REFERENCES dbo.Products (Id),
    ProductName NVARCHAR(150) NOT NULL,
    Qty         INT           NOT NULL CONSTRAINT CK_InvoiceItems_Qty CHECK (Qty > 0),
    UnitPrice   DECIMAL(18,2) NOT NULL,
    GstRate     DECIMAL(5,2)  NOT NULL,
    Amount      DECIMAL(18,2) NOT NULL,
    TaxAmount   DECIMAL(18,2) NOT NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_InvoiceItems_InvoiceId')
    CREATE INDEX IX_InvoiceItems_InvoiceId ON dbo.InvoiceItems (InvoiceId);
GO

IF TYPE_ID('dbo.InvoiceLineType') IS NULL
    CREATE TYPE dbo.InvoiceLineType AS TABLE (ProductId INT NOT NULL, Qty INT NOT NULL);
GO

CREATE OR ALTER PROCEDURE dbo.CreateInvoice
    @CustomerId INT,
    @CreatedBy  NVARCHAR(50),
    @Lines      dbo.InvoiceLineType READONLY,
    @InvoiceId  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;   -- any error rolls the whole invoice back

    IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Id = @CustomerId AND IsActive = 1)
        THROW 50001, 'Customer not found.', 1;
    IF NOT EXISTS (SELECT 1 FROM @Lines) OR EXISTS (SELECT 1 FROM @Lines WHERE Qty <= 0)
        THROW 50002, 'Add at least one product with a quantity above zero.', 1;

    -- The same product on two lines counts as one.
    DECLARE @Needed TABLE (ProductId INT PRIMARY KEY, Qty INT NOT NULL);
    INSERT @Needed SELECT ProductId, SUM(Qty) FROM @Lines GROUP BY ProductId;

    DECLARE @Sold TABLE
    (
        ProductId INT PRIMARY KEY, ProductName NVARCHAR(150), Qty INT,
        UnitPrice DECIMAL(18,2), GstRate DECIMAL(5,2)
    );

    BEGIN TRANSACTION;

    -- Check and reduce stock in one statement, so two users cannot sell the same last item.
    UPDATE p
       SET p.StockQty = p.StockQty - n.Qty
    OUTPUT inserted.Id, inserted.Name, n.Qty, inserted.Price, inserted.GstRate INTO @Sold
      FROM dbo.Products p
      JOIN @Needed n ON n.ProductId = p.Id
     WHERE p.IsActive = 1 AND p.StockQty >= n.Qty;

    IF (SELECT COUNT(*) FROM @Sold) <> (SELECT COUNT(*) FROM @Needed)
    BEGIN
        DECLARE @Message NVARCHAR(400) =
        (
            SELECT TOP (1) CASE
                       WHEN p.Id IS NULL OR p.IsActive = 0 THEN 'A selected product is no longer available.'
                       ELSE CONCAT('Not enough stock for ', p.Name, '. Available: ', p.StockQty, '.')
                   END
              FROM @Needed n
              LEFT JOIN dbo.Products p ON p.Id = n.ProductId
             WHERE n.ProductId NOT IN (SELECT ProductId FROM @Sold)
        );
        ROLLBACK TRANSACTION;
        THROW 50003, @Message, 1;
    END;

    INSERT dbo.Invoices (CustomerId, CreatedBy, SubTotal, TaxTotal)
    SELECT @CustomerId, @CreatedBy,
           SUM(ROUND(UnitPrice * Qty, 2)),
           SUM(ROUND(UnitPrice * Qty * GstRate / 100, 2))
      FROM @Sold;

    SET @InvoiceId = SCOPE_IDENTITY();

    INSERT dbo.InvoiceItems (InvoiceId, ProductId, ProductName, Qty, UnitPrice, GstRate, Amount, TaxAmount)
    SELECT @InvoiceId, ProductId, ProductName, Qty, UnitPrice, GstRate,
           ROUND(UnitPrice * Qty, 2),
           ROUND(UnitPrice * Qty * GstRate / 100, 2)
      FROM @Sold;

    COMMIT TRANSACTION;
END;
GO

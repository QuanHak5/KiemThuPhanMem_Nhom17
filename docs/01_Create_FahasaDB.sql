/*
    FAHASA BOOKSTORE DATABASE
    SQL Server Express / SQL Server Management Studio (SSMS)
    Database: FahasaDB

    Cách chạy:
    1. Mở SQL Server Management Studio (SSMS).
    2. Kết nối đúng instance SQL Server Express của bạn.
    3. Mở file này, nhấn Execute (F5).
    4. Refresh Databases, chọn FahasaDB.

    Lưu ý:
    - Script tạo database mới tên FahasaDB.
    - Nếu database FahasaDB đã tồn tại, script sẽ không xóa dữ liệu cũ.
*/

IF DB_ID(N'FahasaDB') IS NULL
BEGIN
    CREATE DATABASE FahasaDB;
END
GO

USE FahasaDB;
GO

/* =========================
   1. USERS - tài khoản
   ========================= */
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        UserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Username NVARCHAR(50) NOT NULL,
        PasswordHash NVARCHAR(255) NOT NULL,
        FullName NVARCHAR(100) NOT NULL,
        Email NVARCHAR(254) NULL,
        Phone NVARCHAR(20) NULL,
        Role NVARCHAR(20) NOT NULL CONSTRAINT DF_Users_Role DEFAULT N'Customer',
        IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT UQ_Users_Username UNIQUE (Username),
        CONSTRAINT CK_Users_Role CHECK (Role IN (N'Customer', N'Admin'))
    );
END
GO

/* =========================
   2. CATEGORIES - thể loại
   ========================= */
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
    (
        CategoryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
        CategoryName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Categories_IsActive DEFAULT 1,
        CONSTRAINT UQ_Categories_CategoryName UNIQUE (CategoryName)
    );
END
GO

/* =========================
   3. BOOKS - sách
   ========================= */
IF OBJECT_ID(N'dbo.Books', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Books
    (
        BookId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Books PRIMARY KEY,
        CategoryId INT NOT NULL,
        Title NVARCHAR(200) NOT NULL,
        Author NVARCHAR(150) NOT NULL,
        Publisher NVARCHAR(150) NULL,
        ISBN NVARCHAR(20) NULL,
        Description NVARCHAR(MAX) NULL,
        Price DECIMAL(18,2) NOT NULL,
        StockQuantity INT NOT NULL CONSTRAINT DF_Books_StockQuantity DEFAULT 0,
        CoverImageUrl NVARCHAR(500) NULL,
        PublishedDate DATE NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Books_IsActive DEFAULT 1,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Books_CreatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT FK_Books_Categories FOREIGN KEY (CategoryId)
            REFERENCES dbo.Categories(CategoryId),
        CONSTRAINT CK_Books_Price CHECK (Price >= 0),
        CONSTRAINT CK_Books_StockQuantity CHECK (StockQuantity >= 0),
        CONSTRAINT UQ_Books_ISBN UNIQUE (ISBN)
    );
END
GO

/* =========================
   4. CARTS - giỏ hàng
   Mỗi người dùng có tối đa một giỏ đang hoạt động.
   ========================= */
IF OBJECT_ID(N'dbo.Carts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Carts
    (
        CartId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Carts PRIMARY KEY,
        UserId INT NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Carts_CreatedAt DEFAULT SYSDATETIME(),
        UpdatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Carts_UpdatedAt DEFAULT SYSDATETIME(),
        CONSTRAINT FK_Carts_Users FOREIGN KEY (UserId)
            REFERENCES dbo.Users(UserId)
    );
END
GO

IF OBJECT_ID(N'dbo.CartItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CartItems
    (
        CartItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CartItems PRIMARY KEY,
        CartId INT NOT NULL,
        BookId INT NOT NULL,
        Quantity INT NOT NULL,
        AddedAt DATETIME2(0) NOT NULL CONSTRAINT DF_CartItems_AddedAt DEFAULT SYSDATETIME(),
        CONSTRAINT FK_CartItems_Carts FOREIGN KEY (CartId)
            REFERENCES dbo.Carts(CartId) ON DELETE CASCADE,
        CONSTRAINT FK_CartItems_Books FOREIGN KEY (BookId)
            REFERENCES dbo.Books(BookId),
        CONSTRAINT CK_CartItems_Quantity CHECK (Quantity > 0),
        CONSTRAINT UQ_CartItems_Cart_Book UNIQUE (CartId, BookId)
    );
END
GO

/* =========================
   5. ORDERS - đơn hàng
   ========================= */
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders
    (
        OrderId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
        UserId INT NOT NULL,
        OrderDate DATETIME2(0) NOT NULL CONSTRAINT DF_Orders_OrderDate DEFAULT SYSDATETIME(),
        RecipientName NVARCHAR(100) NOT NULL,
        RecipientPhone NVARCHAR(20) NOT NULL,
        ShippingAddress NVARCHAR(500) NOT NULL,
        Note NVARCHAR(500) NULL,
        Subtotal DECIMAL(18,2) NOT NULL,
        ShippingFee DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_ShippingFee DEFAULT 0,
        DiscountAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_DiscountAmount DEFAULT 0,
        TotalAmount DECIMAL(18,2) NOT NULL,
        PaymentMethod NVARCHAR(30) NOT NULL CONSTRAINT DF_Orders_PaymentMethod DEFAULT N'COD',
        PaymentStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_Orders_PaymentStatus DEFAULT N'Unpaid',
        OrderStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_Orders_OrderStatus DEFAULT N'Pending',
        CONSTRAINT FK_Orders_Users FOREIGN KEY (UserId)
            REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_Orders_Amounts CHECK
            (Subtotal >= 0 AND ShippingFee >= 0 AND DiscountAmount >= 0 AND TotalAmount >= 0),
        CONSTRAINT CK_Orders_PaymentMethod CHECK
            (PaymentMethod IN (N'COD', N'BankTransfer', N'Online')),
        CONSTRAINT CK_Orders_PaymentStatus CHECK
            (PaymentStatus IN (N'Unpaid', N'Paid', N'Refunded')),
        CONSTRAINT CK_Orders_OrderStatus CHECK
            (OrderStatus IN (N'Pending', N'Confirmed', N'Shipping', N'Completed', N'Cancelled'))
    );
END
GO

/* =========================
   6. ORDER DETAILS - sách trong đơn hàng
   Lưu giá tại thời điểm mua để không bị thay đổi khi giá sách cập nhật.
   ========================= */
IF OBJECT_ID(N'dbo.OrderDetails', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderDetails
    (
        OrderDetailId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderDetails PRIMARY KEY,
        OrderId INT NOT NULL,
        BookId INT NOT NULL,
        Quantity INT NOT NULL,
        UnitPrice DECIMAL(18,2) NOT NULL,
        LineTotal AS (CONVERT(DECIMAL(18,2), Quantity * UnitPrice)) PERSISTED,
        CONSTRAINT FK_OrderDetails_Orders FOREIGN KEY (OrderId)
            REFERENCES dbo.Orders(OrderId) ON DELETE CASCADE,
        CONSTRAINT FK_OrderDetails_Books FOREIGN KEY (BookId)
            REFERENCES dbo.Books(BookId),
        CONSTRAINT CK_OrderDetails_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_OrderDetails_UnitPrice CHECK (UnitPrice >= 0),
        CONSTRAINT UQ_OrderDetails_Order_Book UNIQUE (OrderId, BookId)
    );
END
GO

/* Indexes for common lookup/filter operations */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Books_CategoryId' AND object_id = OBJECT_ID(N'dbo.Books'))
    CREATE INDEX IX_Books_CategoryId ON dbo.Books(CategoryId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Books_Title' AND object_id = OBJECT_ID(N'dbo.Books'))
    CREATE INDEX IX_Books_Title ON dbo.Books(Title);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_UserId_OrderDate' AND object_id = OBJECT_ID(N'dbo.Orders'))
    CREATE INDEX IX_Orders_UserId_OrderDate ON dbo.Orders(UserId, OrderDate DESC);
GO

/* =========================
   SAMPLE DATA - dữ liệu mẫu
   Seed chỉ khi bảng tương ứng còn trống.
   Mật khẩu mẫu không được tạo ở đây; tài khoản phải được tạo
   từ ứng dụng để lưu PasswordHash hợp lệ.
   ========================= */
IF NOT EXISTS (SELECT 1 FROM dbo.Categories)
BEGIN
    INSERT INTO dbo.Categories (CategoryName, Description)
    VALUES
        (N'Văn học', N'Truyện, tiểu thuyết và tác phẩm văn học'),
        (N'Kinh tế', N'Kinh doanh, quản trị và tài chính'),
        (N'Kỹ năng sống', N'Phát triển bản thân và kỹ năng'),
        (N'Thiếu nhi', N'Sách dành cho thiếu nhi'),
        (N'Giáo khoa - Tham khảo', N'Sách học tập và tài liệu tham khảo'),
        (N'Công nghệ thông tin', N'Lập trình và công nghệ');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Books)
BEGIN
    INSERT INTO dbo.Books
        (CategoryId, Title, Author, Publisher, ISBN, Description, Price, StockQuantity, CoverImageUrl, PublishedDate)
    SELECT c.CategoryId, v.Title, v.Author, v.Publisher, v.ISBN, v.Description,
           v.Price, v.StockQuantity, v.CoverImageUrl, v.PublishedDate
    FROM (VALUES
        (N'Đắc Nhân Tâm', N'Dale Carnegie', N'NXB Tổng hợp TP.HCM', N'9786043441234',
         N'Sách tham khảo về giao tiếp và ứng xử. Dữ liệu mẫu phục vụ kiểm thử website.',
         CONVERT(DECIMAL(18,2), 86000), 25, N'/Content/Images/dac-nhan-tam.jpg', CONVERT(DATE, '1936-10-01')),
        (N'Tuổi Trẻ Đáng Giá Bao Nhiêu', N'Rosie Nguyễn', N'NXB Hội Nhà Văn', N'9786041234567',
         N'Sách về học tập, trải nghiệm và phát triển bản thân. Dữ liệu mẫu.',
         CONVERT(DECIMAL(18,2), 75000), 30, N'/Content/Images/tuoi-tre-dang-gia-bao-nhieu.jpg', CONVERT(DATE, '2016-01-01')),
        (N'Lập Trình C# Cơ Bản', N'Nguyễn Văn A', N'NXB Giáo dục', N'9786047654321',
         N'Sách mẫu minh họa danh mục Công nghệ thông tin.',
         CONVERT(DECIMAL(18,2), 120000), 15, N'/Content/Images/lap-trinh-csharp.jpg', CONVERT(DATE, '2024-01-01'))
    ) AS v(Title, Author, Publisher, ISBN, Description, Price, StockQuantity, CoverImageUrl, PublishedDate)
    INNER JOIN dbo.Categories c
        ON c.CategoryName = CASE
            WHEN v.Title = N'Đắc Nhân Tâm' THEN N'Kỹ năng sống'
            WHEN v.Title = N'Tuổi Trẻ Đáng Giá Bao Nhiêu' THEN N'Kỹ năng sống'
            ELSE N'Công nghệ thông tin'
        END;
END
GO

/* Quick verification */
SELECT N'Users' AS TableName, COUNT(*) AS RowCount FROM dbo.Users
UNION ALL SELECT N'Categories', COUNT(*) FROM dbo.Categories
UNION ALL SELECT N'Books', COUNT(*) FROM dbo.Books
UNION ALL SELECT N'Carts', COUNT(*) FROM dbo.Carts
UNION ALL SELECT N'CartItems', COUNT(*) FROM dbo.CartItems
UNION ALL SELECT N'Orders', COUNT(*) FROM dbo.Orders
UNION ALL SELECT N'OrderDetails', COUNT(*) FROM dbo.OrderDetails;
GO

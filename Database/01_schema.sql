/* =====================================================================
   Маркетплейс GMWOG — схема базы данных (MS SQL Server)
   Нормализация: 3НФ
     • все атрибуты атомарны (1НФ);
     • в таблицах с составным ключом нет частичных зависимостей (2НФ);
     • нет транзитивных зависимостей: справочники (роли, статусы, способы
       получения, категории, ПВЗ) вынесены в отдельные таблицы (3НФ);
     • производные данные НЕ хранятся: средний рейтинг товара и итоговая
       сумма заказа считаются из Reviews / OrderItems (представления ниже).
   ===================================================================== */

IF DB_ID(N'MarketplaceDb') IS NULL
    CREATE DATABASE MarketplaceDb;
GO

USE MarketplaceDb;
GO

/* ---------- Удаление старых объектов (для повторного запуска) ---------- */
IF OBJECT_ID(N'dbo.vw_OrderTotals',  N'V') IS NOT NULL DROP VIEW dbo.vw_OrderTotals;
IF OBJECT_ID(N'dbo.vw_ProductRatings', N'V') IS NOT NULL DROP VIEW dbo.vw_ProductRatings;
IF OBJECT_ID(N'dbo.OrderItems',   N'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID(N'dbo.Orders',       N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.Reviews',      N'U') IS NOT NULL DROP TABLE dbo.Reviews;
IF OBJECT_ID(N'dbo.Favorites',    N'U') IS NOT NULL DROP TABLE dbo.Favorites;
IF OBJECT_ID(N'dbo.CartItems',    N'U') IS NOT NULL DROP TABLE dbo.CartItems;
IF OBJECT_ID(N'dbo.Products',     N'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.Categories',   N'U') IS NOT NULL DROP TABLE dbo.Categories;
IF OBJECT_ID(N'dbo.PickupPoints', N'U') IS NOT NULL DROP TABLE dbo.PickupPoints;
IF OBJECT_ID(N'dbo.OrderStatuses',   N'U') IS NOT NULL DROP TABLE dbo.OrderStatuses;
IF OBJECT_ID(N'dbo.DeliveryMethods', N'U') IS NOT NULL DROP TABLE dbo.DeliveryMethods;
IF OBJECT_ID(N'dbo.Users',        N'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.Roles',        N'U') IS NOT NULL DROP TABLE dbo.Roles;
GO

/* ============================ Справочники ============================ */

CREATE TABLE dbo.Roles
(
    Id   INT          NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL CONSTRAINT UQ_Roles_Name UNIQUE
);

CREATE TABLE dbo.OrderStatuses
(
    Id   INT          NOT NULL CONSTRAINT PK_OrderStatuses PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL CONSTRAINT UQ_OrderStatuses_Name UNIQUE
);

CREATE TABLE dbo.DeliveryMethods
(
    Id   INT          NOT NULL CONSTRAINT PK_DeliveryMethods PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL CONSTRAINT UQ_DeliveryMethods_Name UNIQUE
);

CREATE TABLE dbo.Categories
(
    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL CONSTRAINT UQ_Categories_Name UNIQUE,
    Description NVARCHAR(500) NULL
);

CREATE TABLE dbo.PickupPoints
(
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PickupPoints PRIMARY KEY,
    Name         NVARCHAR(100) NOT NULL,
    Address      NVARCHAR(300) NOT NULL,
    WorkingHours NVARCHAR(100) NULL,
    IsActive     BIT NOT NULL CONSTRAINT DF_PickupPoints_IsActive DEFAULT (1)
);

/* ============================ Пользователи ============================ */

CREATE TABLE dbo.Users
(
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Login        NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Login UNIQUE,
    -- Формат: PBKDF2$<итерации>$<соль base64>$<хеш base64>. Пароль в открытом виде не хранится.
    PasswordHash NVARCHAR(256) NOT NULL,
    RoleId       INT NOT NULL CONSTRAINT FK_Users_Roles REFERENCES dbo.Roles(Id),
    CreatedAt    DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT CK_Users_Login CHECK (LEN(Login) >= 3)
);

/* =============================== Товары =============================== */

CREATE TABLE dbo.Products
(
    Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Name          NVARCHAR(150)  NOT NULL,
    Description   NVARCHAR(2000) NULL,
    Price         DECIMAL(10,2)  NOT NULL,
    CategoryId    INT NOT NULL CONSTRAINT FK_Products_Categories REFERENCES dbo.Categories(Id),
    ImagePath     NVARCHAR(260)  NULL,          -- только имя файла, сама картинка лежит в проекте WPF (папка Images)
    StockQuantity INT NOT NULL CONSTRAINT DF_Products_Stock DEFAULT (0),
    PackQuantity  INT NULL,                     -- штук в упаковке (NULL — товар продаётся поштучно)
    IsAvailable   BIT NOT NULL CONSTRAINT DF_Products_IsAvailable DEFAULT (1),
    CreatedAt     DATETIME2(0) NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    CONSTRAINT CK_Products_Stock CHECK (StockQuantity >= 0),   -- остатки не уходят в минус
    CONSTRAINT CK_Products_Pack  CHECK (PackQuantity IS NULL OR PackQuantity > 0)
);
CREATE INDEX IX_Products_CategoryId ON dbo.Products(CategoryId);
CREATE INDEX IX_Products_Name       ON dbo.Products(Name);

/* ======================= Корзина и избранное ======================= */

CREATE TABLE dbo.CartItems
(
    UserId    INT NOT NULL CONSTRAINT FK_CartItems_Users    REFERENCES dbo.Users(Id) ON DELETE CASCADE,
    ProductId INT NOT NULL CONSTRAINT FK_CartItems_Products REFERENCES dbo.Products(Id),
    Quantity  INT NOT NULL,
    AddedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_CartItems_AddedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_CartItems PRIMARY KEY (UserId, ProductId),
    CONSTRAINT CK_CartItems_Quantity CHECK (Quantity > 0)
);

CREATE TABLE dbo.Favorites
(
    UserId    INT NOT NULL CONSTRAINT FK_Favorites_Users    REFERENCES dbo.Users(Id) ON DELETE CASCADE,
    ProductId INT NOT NULL CONSTRAINT FK_Favorites_Products REFERENCES dbo.Products(Id),
    AddedAt   DATETIME2(0) NOT NULL CONSTRAINT DF_Favorites_AddedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_Favorites PRIMARY KEY (UserId, ProductId)
);

/* =============================== Отзывы =============================== */

CREATE TABLE dbo.Reviews
(
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reviews PRIMARY KEY,
    ProductId INT NOT NULL CONSTRAINT FK_Reviews_Products REFERENCES dbo.Products(Id),
    UserId    INT NOT NULL CONSTRAINT FK_Reviews_Users    REFERENCES dbo.Users(Id) ON DELETE CASCADE,
    Rating    TINYINT NOT NULL,
    Comment   NVARCHAR(1000) NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Reviews_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT CK_Reviews_Rating CHECK (Rating BETWEEN 1 AND 5),
    CONSTRAINT UQ_Reviews_User_Product UNIQUE (ProductId, UserId)   -- один отзыв от пользователя на товар
);

/* =============================== Заказы =============================== */

CREATE TABLE dbo.Orders
(
    Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    UserId           INT NOT NULL CONSTRAINT FK_Orders_Users REFERENCES dbo.Users(Id),
    CreatedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT (SYSDATETIME()),
    StatusId         INT NOT NULL CONSTRAINT FK_Orders_Statuses REFERENCES dbo.OrderStatuses(Id),
    DeliveryMethodId INT NOT NULL CONSTRAINT FK_Orders_DeliveryMethods REFERENCES dbo.DeliveryMethods(Id),
    DeliveryAddress  NVARCHAR(300) NULL,
    PickupPointId    INT NULL CONSTRAINT FK_Orders_PickupPoints REFERENCES dbo.PickupPoints(Id),
    -- 1 = доставка по адресу (нужен адрес), 2 = самовывоз из ПВЗ (нужен ПВЗ)
    CONSTRAINT CK_Orders_Delivery CHECK (
        (DeliveryMethodId = 1 AND DeliveryAddress IS NOT NULL AND PickupPointId IS NULL) OR
        (DeliveryMethodId = 2 AND PickupPointId  IS NOT NULL AND DeliveryAddress IS NULL)
    )
);
CREATE INDEX IX_Orders_UserId ON dbo.Orders(UserId, CreatedAt);

CREATE TABLE dbo.OrderItems
(
    OrderId   INT NOT NULL CONSTRAINT FK_OrderItems_Orders   REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
    ProductId INT NOT NULL CONSTRAINT FK_OrderItems_Products REFERENCES dbo.Products(Id),
    Quantity  INT NOT NULL,
    UnitPrice DECIMAL(10,2) NOT NULL,   -- цена НА МОМЕНТ ПОКУПКИ, не меняется вслед за Products.Price
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderId, ProductId),
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_OrderItems_Price    CHECK (UnitPrice >= 0)
);
GO

/* ============================ Представления ============================ */

-- Средний рейтинг товара считается из всех оценок пользователей
CREATE VIEW dbo.vw_ProductRatings
AS
SELECT p.Id AS ProductId,
       CAST(ISNULL(AVG(CAST(r.Rating AS DECIMAL(4,2))), 0) AS DECIMAL(3,2)) AS AverageRating,
       COUNT(r.Id) AS ReviewsCount
FROM dbo.Products p
LEFT JOIN dbo.Reviews r ON r.ProductId = p.Id
GROUP BY p.Id;
GO

-- Итоговая стоимость заказа = сумма (цена на момент покупки × количество)
CREATE VIEW dbo.vw_OrderTotals
AS
SELECT o.Id AS OrderId,
       SUM(oi.Quantity * oi.UnitPrice) AS TotalAmount
FROM dbo.Orders o
JOIN dbo.OrderItems oi ON oi.OrderId = o.Id
GROUP BY o.Id;
GO

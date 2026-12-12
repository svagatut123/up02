USE master;
GO
IF DB_ID(N'ToyWorld') IS NULL
    CREATE DATABASE [ToyWorld];
GO
USE [ToyWorld];
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

CREATE TABLE Roles (
    RoleId   INT IDENTITY(1,1) CONSTRAINT PK_Roles PRIMARY KEY,
    RoleName NVARCHAR(50) NOT NULL CONSTRAINT UQ_Roles_RoleName UNIQUE
);

CREATE TABLE Users (
    UserId   INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    RoleId   INT NOT NULL CONSTRAINT FK_Users_Roles REFERENCES Roles (RoleId),
    FullName NVARCHAR(100) NOT NULL,
    Login    NVARCHAR(100) NOT NULL CONSTRAINT UQ_Users_Login UNIQUE,
    Password NVARCHAR(50)  NOT NULL
);

CREATE TABLE Categories (
    CategoryId   INT IDENTITY(1,1) CONSTRAINT PK_Categories PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL CONSTRAINT UQ_Categories_CategoryName UNIQUE
);

CREATE TABLE Manufacturers (
    ManufacturerId   INT IDENTITY(1,1) CONSTRAINT PK_Manufacturers PRIMARY KEY,
    ManufacturerName NVARCHAR(100) NOT NULL CONSTRAINT UQ_Manufacturers_ManufacturerName UNIQUE
);

CREATE TABLE Suppliers (
    SupplierId   INT IDENTITY(1,1) CONSTRAINT PK_Suppliers PRIMARY KEY,
    SupplierName NVARCHAR(100) NOT NULL CONSTRAINT UQ_Suppliers_SupplierName UNIQUE
);

CREATE TABLE Units (
    UnitId   INT IDENTITY(1,1) CONSTRAINT PK_Units PRIMARY KEY,
    UnitName NVARCHAR(20) NOT NULL CONSTRAINT UQ_Units_UnitName UNIQUE
);

-- ProductId без IDENTITY: при добавлении товара приложение берёт MAX(ProductId) + 1
CREATE TABLE Products (
    ProductId      INT NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Article        NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Products_Article UNIQUE,
    ProductName    NVARCHAR(300) NOT NULL,
    UnitId         INT NOT NULL CONSTRAINT FK_Products_Units         REFERENCES Units (UnitId),
    Price          DECIMAL(10,2) NOT NULL CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    SupplierId     INT NOT NULL CONSTRAINT FK_Products_Suppliers     REFERENCES Suppliers (SupplierId),
    ManufacturerId INT NOT NULL CONSTRAINT FK_Products_Manufacturers REFERENCES Manufacturers (ManufacturerId),
    CategoryId     INT NOT NULL CONSTRAINT FK_Products_Categories    REFERENCES Categories (CategoryId),
    Discount       INT NOT NULL CONSTRAINT DF_Products_Discount DEFAULT 0
                   CONSTRAINT CK_Products_Discount CHECK (Discount BETWEEN 0 AND 100),
    Quantity       INT NOT NULL CONSTRAINT CK_Products_Quantity CHECK (Quantity >= 0),
    Description    NVARCHAR(MAX) NULL,
    Photo          NVARCHAR(200) NULL   -- путь к фото относительно папки приложения (Images\1.jpg)
);

CREATE TABLE Statuses (
    StatusId   INT IDENTITY(1,1) CONSTRAINT PK_Statuses PRIMARY KEY,
    StatusName NVARCHAR(50) NOT NULL CONSTRAINT UQ_Statuses_StatusName UNIQUE
);

CREATE TABLE PickupPoints (
    PickupPointId INT IDENTITY(1,1) CONSTRAINT PK_PickupPoints PRIMARY KEY,
    Address       NVARCHAR(200) NOT NULL
);

CREATE TABLE Orders (
    OrderId       INT IDENTITY(1,1) CONSTRAINT PK_Orders PRIMARY KEY,
    OrderDate     DATE NOT NULL,
    DeliveryDate  DATE NOT NULL,
    PickupPointId INT NOT NULL CONSTRAINT FK_Orders_PickupPoints REFERENCES PickupPoints (PickupPointId),
    UserId        INT NULL     CONSTRAINT FK_Orders_Users        REFERENCES Users (UserId),
    ReceiveCode   INT NULL,
    StatusId      INT NOT NULL CONSTRAINT FK_Orders_Statuses     REFERENCES Statuses (StatusId),
    CONSTRAINT CK_Orders_Dates CHECK (DeliveryDate >= OrderDate)
);

-- Состав заказа: "артикул, количество" из файла Заказ_import разложен по строкам (3НФ)
CREATE TABLE OrderItems (
    OrderId   INT NOT NULL CONSTRAINT FK_OrderItems_Orders   REFERENCES Orders (OrderId) ON DELETE CASCADE,
    ProductId INT NOT NULL CONSTRAINT FK_OrderItems_Products REFERENCES Products (ProductId),
    Quantity  INT NOT NULL CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderId, ProductId)
);

INSERT INTO dbo.Roles (RoleName) VALUES
    (N'Администратор'),
    (N'Менеджер'),
    (N'Авторизированный клиент');

INSERT INTO dbo.Users (RoleId, FullName, Login, Password) VALUES
    (1, N'Ворсин Петр Евгеньевич', N'94d5ous@gmail.com', N'uzWC67'),
    (1, N'Старикова Елена Павловна', N'uth4iz@mail.com', N'2L6KZG'),
    (1, N'Одинцов Серафим Артёмович', N'yzls62@outlook.com', N'JlFRCZ'),
    (2, N'Михайлюк Анна Вячеславовна', N'1diph5e@tutanota.com', N'8ntwUp'),
    (2, N'Ситдикова Елена Анатольевна', N'tjde7c@yahoo.com', N'YOyhfR'),
    (2, N'Никифорова Весения Николаевна', N'wpmrc3do@tutanota.com', N'RSbvHv'),
    (3, N'Степанов Михаил Артёмович', N'5d4zbu@tutanota.com', N'rwVDh9'),
    (3, N'Ворсин Петр Евгеньевич', N'ptec8ym@yahoo.com', N'LdNyos'),
    (3, N'Старикова Елена Павловна', N'1qz4kw@mail.com', N'gynQMT'),
    (3, N'Сазонов Руслан Германович', N'4np6se@mail.com', N'AtnDjr');

INSERT INTO dbo.Categories (CategoryName) VALUES
    (N'Игровой набор'),
    (N'Конструктор'),
    (N'Детский музыкальный инструмент'),
    (N'Машинка');

INSERT INTO dbo.Manufacturers (ManufacturerName) VALUES
    (N'ABSпластик'),
    (N'BambiniFelici'),
    (N'Junion');

INSERT INTO dbo.Suppliers (SupplierName) VALUES
    (N'Pikeshop'),
    (N'Playbig'),
    (N'Knauf'),
    (N'CHILITOY'),
    (N'Vinylon');

INSERT INTO dbo.Units (UnitName) VALUES
    (N'шт.');

INSERT INTO dbo.Statuses (StatusName) VALUES
    (N'Завершен'),
    (N'Новый');

INSERT INTO dbo.PickupPoints (Address) VALUES
    (N'420151, г. Лесной, ул. Вишневая, 32'),
    (N'125061, г. Лесной, ул. Подгорная, 8'),
    (N'630370, г. Лесной, ул. Шоссейная, 24'),
    (N'400562, г. Лесной, ул. Зеленая, 32'),
    (N'614510, г. Лесной, ул. Маяковского, 47'),
    (N'410542, г. Лесной, ул. Светлая, 46'),
    (N'620839, г. Лесной, ул. Цветочная, 8'),
    (N'443890, г. Лесной, ул. Коммунистическая, 1'),
    (N'603379, г. Лесной, ул. Спортивная, 46'),
    (N'603721, г. Лесной, ул. Гоголя, 41'),
    (N'410172, г. Лесной, ул. Северная, 13'),
    (N'614611, г. Лесной, ул. Молодежная, 50'),
    (N'454311, г.Лесной, ул. Новая, 19'),
    (N'660007, г.Лесной, ул. Октябрьская, 19'),
    (N'603036, г. Лесной, ул. Садовая, 4'),
    (N'394060, г.Лесной, ул. Фрунзе, 43'),
    (N'410661, г. Лесной, ул. Школьная, 50'),
    (N'625590, г. Лесной, ул. Коммунистическая, 20'),
    (N'625683, г. Лесной, ул. 8 Марта'),
    (N'450983, г.Лесной, ул. Комсомольская, 26'),
    (N'394782, г. Лесной, ул. Чехова, 3'),
    (N'603002, г. Лесной, ул. Дзержинского, 28'),
    (N'450558, г. Лесной, ул. Набережная, 30'),
    (N'344288, г. Лесной, ул. Чехова, 1'),
    (N'614164, г.Лесной,  ул. Степная, 30'),
    (N'394242, г. Лесной, ул. Коммунистическая, 43'),
    (N'660540, г. Лесной, ул. Солнечная, 25'),
    (N'125837, г. Лесной, ул. Шоссейная, 40'),
    (N'125703, г. Лесной, ул. Партизанская, 49'),
    (N'625283, г. Лесной, ул. Победы, 46'),
    (N'614753, г. Лесной, ул. Полевая, 35'),
    (N'426030, г. Лесной, ул. Маяковского, 44'),
    (N'450375, г. Лесной ул. Клубная, 44'),
    (N'625560, г. Лесной, ул. Некрасова, 12'),
    (N'630201, г. Лесной, ул. Комсомольская, 17'),
    (N'190949, г. Лесной, ул. Мичурина, 26');

INSERT INTO dbo.Products (ProductId, Article, ProductName, UnitId, Price, SupplierId, ManufacturerId, CategoryId, Discount, Quantity, Description, Photo) VALUES
    (1, N'PMEZMH', N'Детский игровой набор машинок Щенячий патруль / Dogs mini . 9 героев + 9 инерфионных машинок', 1, 1414, 1, 1, 1, 22, 50, N'Детский набор машинок с героями мультсериала «Щенячий патруль» подойдет как для мальчиков, так и для девочек. В детский набор входит 9 фигурок щенков спасателей.', N'Images\1.jpg'),
    (2, N'BPV4MM', N'Конструктор Гарри Поттер Сова Букля 630 деталей совместим с lego harry potter, лего совместимый)', 1, 771, 2, 1, 2, 15, 26, N'Коллекционная модель Букля состоит из множества потрясающих элементов, а также специального механизма внутри. С его помощью можно плавно поднимать-опускать крылья птицы.', N'Images\2.jpg'),
    (3, N'JVL42J', N'Музыкальные инструменты для детей, ксилофон, барабаны, развивающие игрушки, игрушки для детей', 1, 2750, 2, 2, 3, 15, 0, N'Откройте мир музыки для вашего ребенка с этой уникальной игрушкой! Это многофункциональное музыкальное чудо объединяет в себе всё, что нужно для творческого развития.', N'Images\3.jpg'),
    (4, N'F895RB', N'Машинка игрушка диско шар светящаяся музыкальная', 1, 368, 3, 1, 4, 6, 7, N'Светящаяся музыкальная машина с диско шаром переливается разными цветами, играет ритмичные мелодии, объезжает препятствия и крутится, поэтому с ней точно не будет скучно.', N'Images\4.jpg'),
    (5, N'3XBOTN', N'Игровой набор Hot Wheels Action Loop Cyclone Challenge Track, с машинкой и удобным хранением, HTK16', 1, 3426, 3, 2, 1, 10, 21, N'Игровой набор Hot Wheels Action Loop Cyclone Challenge Track - это уникальная игра, которая позволит вам испытать себя и своих друзей в скорости и ловкости. Этот набор состоит из металлической дорожки с циклоном, которая создает потрясающий эффект и добавляет дополнительную сложность в игру.', N'Images\5.jpg'),
    (6, N'3L7RCZ', N'Игровой набор с деревянными машинками Стройплощадка Кран-Паркс, Junion', 1, 7400, 3, 3, 1, 15, 0, N'Игровой набор «Стройплощадка Кран-Паркс Junion» — это большая игрушечная парковка с деревянными машинками и настоящим подъёмным краном, придуманная в Яндексе настоящими родителями.', N'Images\6.jpg'),
    (7, N'S72AM3', N'Синтезатор детский с микрофоном 61 клавиша', 1, 1749, 4, 3, 3, 10, 35, N'Откройте для ребенка дверь в мир музыки с детским синтезатором! Этот компактный инструмент с микрофоном станет верным другом для юных музыкантов, помогая им развивать творческий потенциал и получать удовольствие от игры.', N'Images\7.jpg'),
    (8, N'2G3280', N'Деревянный игровой набор JUNION Стройплощадка "Кран-Паркс" с подъёмным, строительным краном и машинками, 18 предметов, подвижные элементы', 1, 1624, 5, 3, 1, 9, 20, N'Игровой набор «Стройплощадка Кран-Паркс Junion» — это большая игрушечная парковка с деревянными машинками и настоящим подъёмным краном, придуманная в Яндексе настоящими родителями.', N'Images\8.jpg'),
    (9, N'MIO8YV', N'Музыкальная игрушка интерактивная Пульт, детский прорезыватель для малышей', 1, 305, 5, 2, 3, 9, 31, N'Музыкальная игрушка интерактивная Пульт, детский прорезыватель для малышей', N'Images\9.jpg'),
    (10, N'UER2QD', N'Большой набор опытов и экспериментов для детей 14 в 1', 1, 2506, 5, 2, 1, 8, 27, N'Большой набор опытов и экспериментов для детей 14 в 1', N'Images\10.jpg');

-- В заказе №7 исходная дата 30.02.2025 исправлена на 28.02.2025. ФИО заказчика сопоставлено с учётной записью клиента.
SET IDENTITY_INSERT dbo.Orders ON;
INSERT INTO dbo.Orders (OrderId, OrderDate, DeliveryDate, PickupPointId, UserId, ReceiveCode, StatusId) VALUES
    (1, '20250227', '20250420', 1, 7, 901, 1),
    (2, '20240928', '20250421', 11, 8, 902, 1),
    (3, '20250321', '20250422', 2, 9, 903, 1),
    (4, '20250220', '20250423', 11, 10, 904, 1),
    (5, '20250317', '20250424', 2, 7, 905, 1),
    (6, '20250301', '20250425', 15, 8, 906, 1),
    (7, '20250228', '20250426', 3, 9, 907, 1),
    (8, '20250331', '20250427', 19, 10, 908, 2),
    (9, '20250402', '20250428', 5, 9, 909, 2),
    (10, '20250403', '20250429', 19, 10, 910, 2);

SET IDENTITY_INSERT dbo.Orders OFF;
INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity) VALUES
    (1, 1, 2),
    (1, 2, 2),
    (2, 3, 1),
    (2, 4, 1),
    (3, 5, 10),
    (3, 6, 10),
    (4, 7, 5),
    (4, 8, 4),
    (5, 9, 2),
    (5, 10, 2),
    (6, 1, 2),
    (6, 2, 2),
    (7, 3, 1),
    (7, 4, 1),
    (8, 5, 10),
    (8, 6, 10),
    (9, 7, 5),
    (9, 8, 4),
    (10, 9, 2),
    (10, 10, 2);

COMMIT TRANSACTION;
GO

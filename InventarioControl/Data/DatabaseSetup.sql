-- ============================================
-- SISTEMA DE CONTROL DE INVENTARIOS
-- Script de creacion de base de datos
-- ============================================

CREATE DATABASE IF NOT EXISTS InventoryDB;
USE InventoryDB;

-- USUARIOS Y PERMISOS
CREATE TABLE Users (
    UserId INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(50) NOT NULL UNIQUE,
    PasswordHash VARCHAR(256) NOT NULL,
    FullName VARCHAR(100) NOT NULL,
    Email VARCHAR(100),
    RoleId INT NOT NULL,
    IsActive BOOLEAN DEFAULT TRUE,
    LastLogin DATETIME,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    CreatedBy INT
);

CREATE TABLE Roles (
    RoleId INT AUTO_INCREMENT PRIMARY KEY,
    RoleName VARCHAR(50) NOT NULL,
    Description VARCHAR(200)
);

INSERT INTO Roles VALUES (1, 'Administrador', 'Acceso completo al sistema');
INSERT INTO Roles VALUES (2, 'Supervisor', 'Aprueba entradas, salidas y traspasos');
INSERT INTO Roles VALUES (3, 'Usuario', 'Solo puede surtir ordenes asignadas');

-- Contraseña default: Admin123! (hash SHA256)
INSERT INTO Users (Username, PasswordHash, FullName, RoleId) 
VALUES ('admin', '0D9BCFB87FF41E57A95FC9C57B843E6D92E0DB52D65A484A4D71D0F1C9E05A4E', 'Administrador Sistema', 1);

-- CLIENTES
CREATE TABLE Customers (
    CustomerId INT AUTO_INCREMENT PRIMARY KEY,
    CustomerCode VARCHAR(20) NOT NULL UNIQUE,
    CompanyName VARCHAR(100) NOT NULL,
    ContactName VARCHAR(100),
    Phone VARCHAR(20),
    Email VARCHAR(100),
    Address VARCHAR(200),
    RFC VARCHAR(20),
    IsActive BOOLEAN DEFAULT TRUE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- PROVEEDORES
CREATE TABLE Suppliers (
    SupplierId INT AUTO_INCREMENT PRIMARY KEY,
    SupplierCode VARCHAR(20) NOT NULL UNIQUE,
    CompanyName VARCHAR(100) NOT NULL,
    ContactName VARCHAR(100),
    Phone VARCHAR(20),
    Email VARCHAR(100),
    Address VARCHAR(200),
    RFC VARCHAR(20),
    IsActive BOOLEAN DEFAULT TRUE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- CATEGORIAS Y UBICACIONES
CREATE TABLE Categories (
    CategoryId INT AUTO_INCREMENT PRIMARY KEY,
    CategoryName VARCHAR(100) NOT NULL,
    Description VARCHAR(200)
);

CREATE TABLE Warehouses (
    WarehouseId INT AUTO_INCREMENT PRIMARY KEY,
    WarehouseCode VARCHAR(20) NOT NULL UNIQUE,
    WarehouseName VARCHAR(100) NOT NULL,
    Location VARCHAR(200),
    IsActive BOOLEAN DEFAULT TRUE
);

-- PRODUCTOS
CREATE TABLE Products (
    ProductId INT AUTO_INCREMENT PRIMARY KEY,
    ProductCode VARCHAR(50) NOT NULL UNIQUE,
    Barcode VARCHAR(100) UNIQUE,
    ProductName VARCHAR(200) NOT NULL,
    Description TEXT,
    CategoryId INT,
    SupplierId INT,
    Unit VARCHAR(20) DEFAULT 'PZA',
    MinStock INT DEFAULT 0,
    MaxStock INT DEFAULT 9999,
    ReorderPoint INT DEFAULT 0,
    CostPrice DECIMAL(10,2) DEFAULT 0,
    SalePrice DECIMAL(10,2) DEFAULT 0,
    IsActive BOOLEAN DEFAULT TRUE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (CategoryId) REFERENCES Categories(CategoryId),
    FOREIGN KEY (SupplierId) REFERENCES Suppliers(SupplierId)
);

-- INVENTARIO POR ALMACEN
CREATE TABLE Inventory (
    InventoryId INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    WarehouseId INT NOT NULL,
    Quantity DECIMAL(10,2) DEFAULT 0,
    LastUpdated DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (ProductId) REFERENCES Products(ProductId),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouses(WarehouseId),
    UNIQUE KEY (ProductId, WarehouseId)
);

-- FACTURAS (para relacionar con recepciones)
CREATE TABLE Invoices (
    InvoiceId INT AUTO_INCREMENT PRIMARY KEY,
    InvoiceNumber VARCHAR(50) NOT NULL,
    InvoiceType ENUM('COMPRA','VENTA') NOT NULL,
    SupplierId INT,
    CustomerId INT,
    InvoiceDate DATE NOT NULL,
    TotalAmount DECIMAL(12,2),
    Notes TEXT,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    CreatedBy INT,
    FOREIGN KEY (SupplierId) REFERENCES Suppliers(SupplierId),
    FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId)
);

-- MOVIMIENTOS DE INVENTARIO (entradas, salidas, traspasos)
CREATE TABLE InventoryMovements (
    MovementId INT AUTO_INCREMENT PRIMARY KEY,
    MovementType ENUM('ENTRADA','SALIDA','TRASPASO') NOT NULL,
    MovementDate DATETIME DEFAULT CURRENT_TIMESTAMP,
    ReferenceNumber VARCHAR(50),
    InvoiceId INT,
    SourceWarehouseId INT,
    DestWarehouseId INT,
    CustomerId INT,
    SupplierId INT,
    Notes TEXT,
    Status ENUM('PENDIENTE','APROBADO','RECHAZADO','COMPLETADO') DEFAULT 'PENDIENTE',
    CreatedBy INT NOT NULL,
    ApprovedBy INT,
    ApprovedAt DATETIME,
    CompletedBy INT,
    CompletedAt DATETIME,
    FOREIGN KEY (InvoiceId) REFERENCES Invoices(InvoiceId),
    FOREIGN KEY (SourceWarehouseId) REFERENCES Warehouses(WarehouseId),
    FOREIGN KEY (DestWarehouseId) REFERENCES Warehouses(WarehouseId),
    FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId),
    FOREIGN KEY (SupplierId) REFERENCES Suppliers(SupplierId)
);

-- DETALLE DE MOVIMIENTOS
CREATE TABLE MovementDetails (
    DetailId INT AUTO_INCREMENT PRIMARY KEY,
    MovementId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity DECIMAL(10,2) NOT NULL,
    UnitCost DECIMAL(10,2),
    ScannedBarcode VARCHAR(100),
    Verified BOOLEAN DEFAULT FALSE,
    FOREIGN KEY (MovementId) REFERENCES InventoryMovements(MovementId),
    FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
);

-- ORDENES DE TRABAJO (asignadas a usuarios normales)
CREATE TABLE WorkOrders (
    OrderId INT AUTO_INCREMENT PRIMARY KEY,
    OrderNumber VARCHAR(50) NOT NULL UNIQUE,
    OrderType ENUM('SURTIDO','RECEPCION') NOT NULL,
    AssignedTo INT NOT NULL,
    WarehouseId INT,
    CustomerId INT,
    Priority ENUM('BAJA','MEDIA','ALTA','URGENTE') DEFAULT 'MEDIA',
    DueDate DATETIME,
    Status ENUM('PENDIENTE','EN_PROCESO','COMPLETADA','CANCELADA') DEFAULT 'PENDIENTE',
    Notes TEXT,
    CreatedBy INT NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    CompletedAt DATETIME,
    FOREIGN KEY (AssignedTo) REFERENCES Users(UserId),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouses(WarehouseId),
    FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId)
);

CREATE TABLE WorkOrderDetails (
    DetailId INT AUTO_INCREMENT PRIMARY KEY,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    QuantityRequired DECIMAL(10,2) NOT NULL,
    QuantitySurted DECIMAL(10,2) DEFAULT 0,
    Verified BOOLEAN DEFAULT FALSE,
    FOREIGN KEY (OrderId) REFERENCES WorkOrders(OrderId),
    FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
);

-- LOG DE AUDITORIA
CREATE TABLE AuditLog (
    LogId INT AUTO_INCREMENT PRIMARY KEY,
    UserId INT,
    Action VARCHAR(100) NOT NULL,
    TableName VARCHAR(50),
    RecordId INT,
    OldValues TEXT,
    NewValues TEXT,
    IPAddress VARCHAR(50),
    LogDate DATETIME DEFAULT CURRENT_TIMESTAMP
);

-- SESIONES ACTIVAS
CREATE TABLE UserSessions (
    SessionId INT AUTO_INCREMENT PRIMARY KEY,
    UserId INT NOT NULL,
    LoginTime DATETIME DEFAULT CURRENT_TIMESTAMP,
    LogoutTime DATETIME,
    IPAddress VARCHAR(50)
);

-- INDICES
CREATE INDEX idx_products_barcode ON Products(Barcode);
CREATE INDEX idx_movements_type ON InventoryMovements(MovementType, Status);
CREATE INDEX idx_movements_date ON InventoryMovements(MovementDate);
CREATE INDEX idx_workorders_assigned ON WorkOrders(AssignedTo, Status);

-- DATOS INICIALES
INSERT INTO Categories VALUES (1, 'General', 'Categoria general');
INSERT INTO Warehouses VALUES (1, 'ALM-01', 'Almacen Principal', 'Bodega A', TRUE);

CREATE DATABASE InventoryDb;
GO
USE InventoryDb;
GO

CREATE TABLE Products (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Price DECIMAL(18, 2) NOT NULL,
    Stock INT NOT NULL
);

CREATE TABLE AuditLogs (
    LogId INT IDENTITY(1,1) PRIMARY KEY,
    Action NVARCHAR(255) NOT NULL,
    CreatedAt DATETIME2 DEFAULT GETDATE()
);

INSERT INTO Products (Name, Price, Stock) VALUES 
('Mechanical Keyboard', 89.99, 50),
('Wireless Mouse', 45.50, 120);

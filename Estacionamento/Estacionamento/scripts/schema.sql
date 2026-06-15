USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'Estacionamento')
BEGIN
    CREATE DATABASE Estacionamento;
END
GO

USE Estacionamento;
GO

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Veiculos' AND xtype='U')
BEGIN
    CREATE TABLE Veiculos (
        Id          INT IDENTITY(1,1) PRIMARY KEY,
        Placa       VARCHAR(10)  NOT NULL UNIQUE,
        Modelo      VARCHAR(100) NOT NULL,
        Cor         VARCHAR(50)  NOT NULL,
        TipoVeiculo INT          NOT NULL, 
        TaxaCarga   DECIMAL(10,2) NULL,     
        CriadoEm   DATETIME     NOT NULL DEFAULT GETDATE(),

        CONSTRAINT CHK_TipoVeiculo CHECK (TipoVeiculo IN (0, 1, 2))
    );
END
GO

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Tickets' AND xtype='U')
BEGIN
    CREATE TABLE Tickets (
        Id           INT IDENTITY(1,1) PRIMARY KEY,
        VeiculoId    INT          NOT NULL,
        NumeroVaga   VARCHAR(10)  NOT NULL,
        DataEntrada  DATETIME     NOT NULL DEFAULT GETDATE(),
        DataSaida    DATETIME     NULL,
        ValorTotal   DECIMAL(10,2) NULL,
        Status       INT          NOT NULL DEFAULT 0, 
        CriadoEm    DATETIME     NOT NULL DEFAULT GETDATE(),

        CONSTRAINT FK_Tickets_Veiculos FOREIGN KEY (VeiculoId) REFERENCES Veiculos(Id),
        CONSTRAINT CHK_StatusTicket CHECK (Status IN (0, 1, 2))
    );
END
GO

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Pagamentos' AND xtype='U')
BEGIN
    CREATE TABLE Pagamentos (
        Id             INT IDENTITY(1,1) PRIMARY KEY,
        TicketId       INT           NOT NULL UNIQUE,
        TipoPagamento  INT           NOT NULL,  
        ValorPago      DECIMAL(10,2) NOT NULL,
        Troco          DECIMAL(10,2) NULL,       
        DataPagamento  DATETIME      NOT NULL DEFAULT GETDATE(),

        CONSTRAINT FK_Pagamentos_Tickets FOREIGN KEY (TicketId) REFERENCES Tickets(Id),
        CONSTRAINT CHK_TipoPagamento CHECK (TipoPagamento IN (0, 1)),
        CONSTRAINT CHK_ValorPago CHECK (ValorPago >= 0)
    );
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Veiculos_Placa')
    CREATE INDEX IX_Veiculos_Placa ON Veiculos(Placa);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Tickets_VeiculoId')
    CREATE INDEX IX_Tickets_VeiculoId ON Tickets(VeiculoId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Tickets_Status')
    CREATE INDEX IX_Tickets_Status ON Tickets(Status);
GO


IF NOT EXISTS (SELECT TOP 1 1 FROM Veiculos)
BEGIN
    INSERT INTO Veiculos (Placa, Modelo, Cor, TipoVeiculo, TaxaCarga)
    VALUES
        ('ABC1234', 'Fiat Uno',      'Branco', 0, NULL),
        ('XYZ9876', 'Honda CG 160',  'Preto',  1, NULL),
        ('MNO5555', 'Volvo FH',      'Cinza',  2, 15.00);
END
GO

PRINT 'Schema criado com sucesso!';
GO

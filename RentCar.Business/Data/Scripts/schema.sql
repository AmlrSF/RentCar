-- RentCar schema (executed automatically on first start; safe to run manually in SSMS too).
-- Enum columns store integers. See RentCar.Models/Enums for the meaning of each value.

CREATE TABLE dbo.Users(
    Id               INT IDENTITY(1,1) PRIMARY KEY,
    FullName         NVARCHAR(120) NOT NULL,
    Email            NVARCHAR(160) NOT NULL,
    Phone            NVARCHAR(30)  NULL,
    PasswordHash     NVARCHAR(300) NULL,            -- NULL for Google-only accounts
    GoogleId         NVARCHAR(100) NULL,
    Role             INT NOT NULL,                  -- 1 Admin, 2 Renter, 3 Client
    IsActive         BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    FailedLoginCount INT NOT NULL CONSTRAINT DF_Users_Failed DEFAULT 0,
    LockedUntil      DATETIME2 NULL,
    LastLoginAt      DATETIME2 NULL,
    CreatedAt        DATETIME2 NOT NULL CONSTRAINT DF_Users_Created DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_Role CHECK (Role IN (1,2,3))
);
GO
CREATE TABLE dbo.Cars(
    Id                  INT IDENTITY(1,1) PRIMARY KEY,
    Brand               NVARCHAR(50)  NOT NULL,
    Model               NVARCHAR(50)  NOT NULL,
    [Year]              INT NOT NULL,
    Plate               NVARCHAR(30)  NOT NULL,
    Vin                 NVARCHAR(30)  NULL,
    Category            INT NOT NULL,
    Color               NVARCHAR(30)  NULL,
    Transmission        INT NOT NULL,
    FuelType            INT NOT NULL,
    Seats               INT NOT NULL CONSTRAINT DF_Cars_Seats DEFAULT 5,
    Doors               INT NOT NULL CONSTRAINT DF_Cars_Doors DEFAULT 4,
    Mileage             INT NOT NULL CONSTRAINT DF_Cars_Mileage DEFAULT 0,
    DailyPrice          DECIMAL(10,2) NOT NULL,
    Status              INT NOT NULL CONSTRAINT DF_Cars_Status DEFAULT 1,   -- 1 Available, 2 Rented, 3 Maintenance
    ImagePath           NVARCHAR(300) NULL,
    Description         NVARCHAR(1000) NULL,
    Features            NVARCHAR(500) NULL,
    InsuranceExpiry     DATE NULL,
    InspectionExpiry    DATE NULL,
    NextMaintenanceDate DATE NULL,
    IsActive            BIT NOT NULL CONSTRAINT DF_Cars_IsActive DEFAULT 1,
    CreatedAt           DATETIME2 NOT NULL CONSTRAINT DF_Cars_Created DEFAULT SYSDATETIME(),
    CONSTRAINT CK_Cars_Price CHECK (DailyPrice > 0)
);
GO
CREATE UNIQUE INDEX UX_Cars_Plate ON dbo.Cars(Plate) WHERE IsActive = 1;
GO
CREATE TABLE dbo.Clients(
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    FullName      NVARCHAR(120) NOT NULL,
    Phone         NVARCHAR(30)  NULL,
    Email         NVARCHAR(160) NULL,
    NationalId    NVARCHAR(40)  NULL,
    LicenseNumber NVARCHAR(50)  NULL,
    LicenseExpiry DATE NULL,
    DateOfBirth   DATE NULL,
    Address       NVARCHAR(250) NULL,
    City          NVARCHAR(80)  NULL,
    Country       NVARCHAR(80)  NULL,
    Notes         NVARCHAR(500) NULL,
    IsBlacklisted BIT NOT NULL CONSTRAINT DF_Clients_Black DEFAULT 0,
    UserId        INT NULL CONSTRAINT FK_Clients_Users REFERENCES dbo.Users(Id),
    CreatedAt     DATETIME2 NOT NULL CONSTRAINT DF_Clients_Created DEFAULT SYSDATETIME()
);
GO
CREATE INDEX IX_Clients_UserId ON dbo.Clients(UserId);
GO
CREATE TABLE dbo.Rentals(
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    CarId           INT NOT NULL CONSTRAINT FK_Rentals_Cars REFERENCES dbo.Cars(Id),
    ClientId        INT NOT NULL CONSTRAINT FK_Rentals_Clients REFERENCES dbo.Clients(Id),
    CreatedByUserId INT NULL CONSTRAINT FK_Rentals_Users REFERENCES dbo.Users(Id),
    StartDate       DATE NOT NULL,
    EndDate         DATE NOT NULL,
    ActualReturnDate DATE NULL,
    Days            INT NOT NULL,
    DailyRate       DECIMAL(10,2) NOT NULL,
    Discount        DECIMAL(10,2) NOT NULL CONSTRAINT DF_Rentals_Discount DEFAULT 0,
    ExtraFees       DECIMAL(10,2) NOT NULL CONSTRAINT DF_Rentals_Extra DEFAULT 0,
    TotalPrice      DECIMAL(10,2) NOT NULL,
    Deposit         DECIMAL(10,2) NOT NULL CONSTRAINT DF_Rentals_Deposit DEFAULT 0,
    PickupLocation  NVARCHAR(150) NULL,
    ReturnLocation  NVARCHAR(150) NULL,
    StartMileage    INT NULL,
    EndMileage      INT NULL,
    Status          INT NOT NULL CONSTRAINT DF_Rentals_Status DEFAULT 1,  -- 1 Pending 2 Confirmed 3 Active 4 Completed 5 Cancelled
    Notes           NVARCHAR(500) NULL,
    CreatedAt       DATETIME2 NOT NULL CONSTRAINT DF_Rentals_Created DEFAULT SYSDATETIME(),
    CONSTRAINT CK_Rentals_Dates CHECK (EndDate > StartDate)
);
GO
CREATE INDEX IX_Rentals_Car_Dates ON dbo.Rentals(CarId, StartDate, EndDate);
CREATE INDEX IX_Rentals_Client ON dbo.Rentals(ClientId);
CREATE INDEX IX_Rentals_Status ON dbo.Rentals(Status);
GO
CREATE TABLE dbo.Payments(
    Id               INT IDENTITY(1,1) PRIMARY KEY,
    RentalId         INT NOT NULL CONSTRAINT FK_Payments_Rentals REFERENCES dbo.Rentals(Id),
    Amount           DECIMAL(10,2) NOT NULL,
    Method           INT NOT NULL,       -- 1 Cash 2 Card 3 BankTransfer 4 Cheque
    Kind             INT NOT NULL,       -- 1 Payment 2 Refund
    Reference        NVARCHAR(80) NULL,
    Notes            NVARCHAR(300) NULL,
    ReceivedByUserId INT NULL CONSTRAINT FK_Payments_Users REFERENCES dbo.Users(Id),
    PaidAt           DATETIME2 NOT NULL CONSTRAINT DF_Payments_PaidAt DEFAULT SYSDATETIME(),
    CreatedAt        DATETIME2 NOT NULL CONSTRAINT DF_Payments_Created DEFAULT SYSDATETIME(),
    CONSTRAINT CK_Payments_Amount CHECK (Amount > 0)
);
GO
CREATE INDEX IX_Payments_Rental ON dbo.Payments(RentalId);
CREATE INDEX IX_Payments_PaidAt ON dbo.Payments(PaidAt);
GO
CREATE TABLE dbo.MaintenanceRecords(
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    CarId       INT NOT NULL CONSTRAINT FK_Maint_Cars REFERENCES dbo.Cars(Id),
    Type        INT NOT NULL,
    Description NVARCHAR(300) NULL,
    Cost        DECIMAL(10,2) NOT NULL CONSTRAINT DF_Maint_Cost DEFAULT 0,
    ServiceDate DATE NOT NULL,
    Mileage     INT NULL,
    Workshop    NVARCHAR(120) NULL,
    NextDueDate DATE NULL,
    IsCompleted BIT NOT NULL CONSTRAINT DF_Maint_Done DEFAULT 0,
    CreatedAt   DATETIME2 NOT NULL CONSTRAINT DF_Maint_Created DEFAULT SYSDATETIME()
);
GO
CREATE INDEX IX_Maint_Car ON dbo.MaintenanceRecords(CarId);
GO
CREATE TABLE dbo.SchemaInfo(Version INT NOT NULL);
INSERT dbo.SchemaInfo(Version) VALUES (1);
GO

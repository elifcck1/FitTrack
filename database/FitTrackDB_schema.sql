/*
    FitTrackDB – development copy of the team schema
    ------------------------------------------------
    The real database is Esma's FitTrackDB.mdf (Database & Analytics).
    This script recreates the same tables, columns, keys and indexes
    (checked against her .mdf on 2026-12-21) so that the AI/turnstile
    module and its integration tests run against the same shape without
    needing her file. If her schema changes, update this script to match.

    Run once (Visual Studio > SQL Server Object Explorer > (localdb)\MSSQLLocalDB
    > New Query, or from a terminal):
        sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i database\FitTrackDB_dev_schema.sql

    Safe to run again: it only creates what is missing and seeds sample data
    only when dbo.Members is empty. All sample people are fictional.
*/

IF DB_ID(N'FitTrackDB') IS NULL
    CREATE DATABASE FitTrackDB;
GO

USE FitTrackDB;
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users
(
    UserID        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Username      NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    PasswordHash  NVARCHAR(256) NOT NULL,
    Role          NVARCHAR(20)  NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN (N'Admin', N'Staff'))
);
GO

IF OBJECT_ID(N'dbo.Packages', N'U') IS NULL
CREATE TABLE dbo.Packages
(
    PackageID     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Packages PRIMARY KEY,
    PackageName   NVARCHAR(100) NOT NULL,
    DurationDays  INT           NOT NULL CONSTRAINT CK_Packages_Duration CHECK (DurationDays > 0),
    Price         DECIMAL(10,2) NOT NULL CONSTRAINT CK_Packages_Price CHECK (Price >= 0)
);
GO

IF OBJECT_ID(N'dbo.Members', N'U') IS NULL
CREATE TABLE dbo.Members
(
    MemberID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Members PRIMARY KEY,
    PackageID     INT           NOT NULL CONSTRAINT FK_Members_Packages REFERENCES dbo.Packages (PackageID),
    FullName      NVARCHAR(100) NOT NULL,
    PhoneNumber   NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Members_Phone UNIQUE,
    StartDate     DATE          NOT NULL,
    EndDate       DATE          NOT NULL,
    IsActive      BIT           NOT NULL CONSTRAINT DF_Members_IsActive DEFAULT (1),
    CONSTRAINT CK_Members_Dates CHECK (EndDate >= StartDate)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Members_PackageID')
    CREATE INDEX IX_Members_PackageID ON dbo.Members (PackageID);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Members_IsActive_EndDate')
    CREATE INDEX IX_Members_IsActive_EndDate ON dbo.Members (IsActive, EndDate);
GO

IF OBJECT_ID(N'dbo.Attendance', N'U') IS NULL
CREATE TABLE dbo.Attendance
(
    AttendanceID  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Attendance PRIMARY KEY,
    MemberID      INT          NOT NULL CONSTRAINT FK_Attendance_Members REFERENCES dbo.Members (MemberID),
    CheckInTime   DATETIME2(0) NOT NULL CONSTRAINT DF_Attendance_CheckInTime DEFAULT (SYSDATETIME()),
    TurnstileGate NVARCHAR(30) NOT NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Attendance_MemberID')
    CREATE INDEX IX_Attendance_MemberID ON dbo.Attendance (MemberID);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Attendance_CheckInTime')
    CREATE INDEX IX_Attendance_CheckInTime ON dbo.Attendance (CheckInTime);
GO

IF OBJECT_ID(N'dbo.MemberPlans', N'U') IS NULL
CREATE TABLE dbo.MemberPlans
(
    PlanID        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MemberPlans PRIMARY KEY,
    MemberID      INT           NOT NULL CONSTRAINT FK_MemberPlans_Members REFERENCES dbo.Members (MemberID),
    FitnessGoal   NVARCHAR(150) NOT NULL,
    PlanDetails   NVARCHAR(MAX) NOT NULL,   -- AI plans are JSON; other plans may be plain text
    GeneratedDate DATETIME2(0)  NOT NULL CONSTRAINT DF_MemberPlans_GeneratedDate DEFAULT (SYSDATETIME())
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MemberPlans_MemberID')
    CREATE INDEX IX_MemberPlans_MemberID ON dbo.MemberPlans (MemberID);
GO

/* ---------- synthetic sample data (only if empty) ---------- */

IF NOT EXISTS (SELECT 1 FROM dbo.Packages)
    INSERT INTO dbo.Packages (PackageName, DurationDays, Price) VALUES
        (N'Aylık Standart',   30,  1250.00),
        (N'3 Aylık Avantaj',  90,  3300.00),
        (N'Yıllık VIP',      365, 10800.00);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Members)
BEGIN
    DECLARE @today DATE = CAST(GETDATE() AS DATE);
    DECLARE @monthly INT   = (SELECT PackageID FROM dbo.Packages WHERE PackageName = N'Aylık Standart');
    DECLARE @quarterly INT = (SELECT PackageID FROM dbo.Packages WHERE PackageName = N'3 Aylık Avantaj');
    DECLARE @annual INT    = (SELECT PackageID FROM dbo.Packages WHERE PackageName = N'Yıllık VIP');

    -- One member per turnstile case: active, expiring soon, expired,
    -- inactive and not started yet. Phone numbers are stored in different
    -- formats on purpose (the turnstile compares the last 10 digits).
    INSERT INTO dbo.Members (PackageID, FullName, PhoneNumber, StartDate, EndDate, IsActive) VALUES
        (@quarterly, N'Ahmet Yılmaz',  N'0532 111 22 33',    DATEADD(DAY, -20, @today),  DATEADD(DAY, 70, @today),  1),
        (@monthly,   N'Ayşe Demir',    N'05421112233',       DATEADD(DAY, -27, @today),  DATEADD(DAY, 3, @today),   1),
        (@monthly,   N'Mehmet Kaya',   N'+90 555 000 11 22', DATEADD(DAY, -40, @today),  DATEADD(DAY, -10, @today), 1),
        (@annual,    N'Zeynep Arslan', N'0533 444 55 66',    DATEADD(DAY, -100, @today), DATEADD(DAY, 265, @today), 0),
        (@monthly,   N'Can Öztürk',    N'0544 777 88 99',    DATEADD(DAY, 5, @today),    DATEADD(DAY, 35, @today),  1),
        (@annual,    N'Elif Şahin',    N'0530 999 00 11',    DATEADD(DAY, -200, @today), DATEADD(DAY, 165, @today), 1);
END
GO

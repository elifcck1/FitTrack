/*
    FitTrackDB – schema (tables, keys, indexes; no data)
    ----------------------------------------------------
    The team schema designed by Esma Arıcı (Database & Analytics), written
    as a script from her FitTrackDB.mdf (checked 2026-12-21). A script is
    kept in git instead of the .mdf file: binary database files change on
    every run and cannot be merged.

    Create the database (Visual Studio > SQL Server Object Explorer >
    (localdb)\MSSQLLocalDB > New Query, or from a terminal):
        sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i database\FitTrackDB_schema.sql
        sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i database\FitTrackDB_sample_data.sql

    Safe to run again: it only creates what is missing.
    If the schema changes, change it here so everyone gets the same tables.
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

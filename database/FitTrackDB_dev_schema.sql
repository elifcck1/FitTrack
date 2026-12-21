/*
    FitTrackDB – development schema (5 tables from the preliminary report)
    ---------------------------------------------------------------------
    Lets the AI + turnstile module run against LocalDB before the team's
    final schema script exists. The final script (Database & Analytics)
    replaces this one; the AI/turnstile code only relies on the columns
    listed in the report.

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
    PackageName   NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Packages_Name UNIQUE,
    DurationDays  INT           NOT NULL CONSTRAINT CK_Packages_Duration CHECK (DurationDays > 0),
    Price         DECIMAL(10,2) NOT NULL CONSTRAINT CK_Packages_Price CHECK (Price >= 0)
);
GO

IF OBJECT_ID(N'dbo.Members', N'U') IS NULL
CREATE TABLE dbo.Members
(
    MemberID      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Members PRIMARY KEY,
    PackageID     INT           NULL CONSTRAINT FK_Members_Packages REFERENCES dbo.Packages (PackageID),
    FullName      NVARCHAR(100) NOT NULL,
    PhoneNumber   NVARCHAR(20)  NULL,
    StartDate     DATE          NOT NULL,
    EndDate       DATE          NOT NULL,
    IsActive      BIT           NOT NULL CONSTRAINT DF_Members_IsActive DEFAULT (1),
    CONSTRAINT CK_Members_Dates CHECK (EndDate >= StartDate)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Members_PackageID')
    CREATE INDEX IX_Members_PackageID ON dbo.Members (PackageID);
GO

-- Members are soft-deleted (IsActive = 0), so attendance history is never
-- cascaded away: NO ACTION blocks deleting a member who has check-ins.
IF OBJECT_ID(N'dbo.Attendance', N'U') IS NULL
CREATE TABLE dbo.Attendance
(
    AttendanceID  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Attendance PRIMARY KEY,
    MemberID      INT          NOT NULL CONSTRAINT FK_Attendance_Members REFERENCES dbo.Members (MemberID) ON DELETE NO ACTION,
    CheckInTime   DATETIME2(0) NOT NULL CONSTRAINT DF_Attendance_CheckInTime DEFAULT (SYSDATETIME()),
    TurnstileGate NVARCHAR(50) NOT NULL
);
GO

-- Serves "last check-in of this member" (double-scan rule) and the recent list.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Attendance_Member_Time')
    CREATE INDEX IX_Attendance_Member_Time ON dbo.Attendance (MemberID, CheckInTime DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Attendance_Time')
    CREATE INDEX IX_Attendance_Time ON dbo.Attendance (CheckInTime DESC);
GO

IF OBJECT_ID(N'dbo.MemberPlans', N'U') IS NULL
CREATE TABLE dbo.MemberPlans
(
    PlanID        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MemberPlans PRIMARY KEY,
    MemberID      INT           NOT NULL CONSTRAINT FK_MemberPlans_Members REFERENCES dbo.Members (MemberID) ON DELETE CASCADE,
    FitnessGoal   NVARCHAR(50)  NOT NULL,
    PlanDetails   NVARCHAR(MAX) NOT NULL CONSTRAINT CK_MemberPlans_Json CHECK (ISJSON(PlanDetails) = 1),
    GeneratedDate DATETIME2(0)  NOT NULL CONSTRAINT DF_MemberPlans_GeneratedDate DEFAULT (SYSDATETIME())
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_MemberPlans_Member_Date')
    CREATE INDEX IX_MemberPlans_Member_Date ON dbo.MemberPlans (MemberID, GeneratedDate DESC);
GO

/* ---------- synthetic sample data (only if empty) ---------- */

IF NOT EXISTS (SELECT 1 FROM dbo.Packages)
    INSERT INTO dbo.Packages (PackageName, DurationDays, Price) VALUES
        (N'Monthly',    30,   1200.00),
        (N'Quarterly',  90,   3200.00),
        (N'Annual',    365,  11000.00);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Members)
BEGIN
    DECLARE @today DATE = CAST(GETDATE() AS DATE);
    DECLARE @monthly INT   = (SELECT PackageID FROM dbo.Packages WHERE PackageName = N'Monthly');
    DECLARE @quarterly INT = (SELECT PackageID FROM dbo.Packages WHERE PackageName = N'Quarterly');
    DECLARE @annual INT    = (SELECT PackageID FROM dbo.Packages WHERE PackageName = N'Annual');

    -- One member per turnstile case: active, expiring soon, expired,
    -- inactive, not started yet, and two members sharing a phone number.
    INSERT INTO dbo.Members (PackageID, FullName, PhoneNumber, StartDate, EndDate, IsActive) VALUES
        (@quarterly, N'Ahmet Yılmaz',  N'0532 111 22 33',    DATEADD(DAY, -20, @today),  DATEADD(DAY, 70, @today),  1),
        (@monthly,   N'Ayşe Demir',    N'05421112233',       DATEADD(DAY, -27, @today),  DATEADD(DAY, 3, @today),   1),
        (@monthly,   N'Mehmet Kaya',   N'+90 555 000 11 22', DATEADD(DAY, -40, @today),  DATEADD(DAY, -10, @today), 1),
        (@annual,    N'Zeynep Arslan', N'0533 444 55 66',    DATEADD(DAY, -100, @today), DATEADD(DAY, 265, @today), 0),
        (@monthly,   N'Can Öztürk',    N'0544 777 88 99',    DATEADD(DAY, 5, @today),    DATEADD(DAY, 35, @today),  1),
        (@annual,    N'Elif Şahin',    N'0530 999 00 11',    DATEADD(DAY, -200, @today), DATEADD(DAY, 165, @today), 1),
        (@annual,    N'Burak Şahin',   N'0530 999 00 11',    DATEADD(DAY, -200, @today), DATEADD(DAY, 165, @today), 1);
END
GO

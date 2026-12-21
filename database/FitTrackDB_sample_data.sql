/*
    FitTrackDB - sample data
    ------------------------
    Exported from Esma Arıcı's FitTrackDB.mdf on 2026-12-21. All people are fictional.
    Her data was created relative to the current date, so dates and times here are
    written relative to the moment the script runs (same membership states on demo day).

    Run after FitTrackDB_schema.sql. Inserts only into empty tables, so it is safe to run again.
*/

USE FitTrackDB;
GO

DECLARE @today DATE = CAST(GETDATE() AS DATE);
DECLARE @now DATETIME2(0) = SYSDATETIME();

IF NOT EXISTS (SELECT 1 FROM dbo.Users)
BEGIN
    SET IDENTITY_INSERT dbo.Users ON;
    INSERT INTO dbo.Users (UserID, Username, PasswordHash, Role) VALUES
        (1, N'admin', N'240BE518FABD2724DDB6F04EEB1DA5967448D7E831C08C8FA822809F74C720A9', N'Admin'),
        (2, N'resepsiyon1', N'10176E7B7B24D317ACFCF8D2064CFD2F24E154F7B5A96603077D5EF813D6A6B6', N'Staff');
    SET IDENTITY_INSERT dbo.Users OFF;
END

IF NOT EXISTS (SELECT 1 FROM dbo.Packages)
BEGIN
    SET IDENTITY_INSERT dbo.Packages ON;
    INSERT INTO dbo.Packages (PackageID, PackageName, DurationDays, Price) VALUES
        (1, N'Aylık Standart', 30, 1250.00),
        (2, N'3 Aylık Avantaj', 90, 3300.00),
        (3, N'6 Aylık Pro', 180, 6000.00),
        (4, N'Yıllık VIP', 365, 10800.00);
    SET IDENTITY_INSERT dbo.Packages OFF;
END

IF NOT EXISTS (SELECT 1 FROM dbo.Members)
BEGIN
    SET IDENTITY_INSERT dbo.Members ON;
    INSERT INTO dbo.Members (MemberID, PackageID, FullName, PhoneNumber, StartDate, EndDate, IsActive) VALUES
        (1, 1, N'Ahmet Yılmaz', N'05001112233', DATEADD(DAY, -10, @today), DATEADD(DAY, 20, @today), 1),
        (2, 2, N'Ayşe Demir', N'05002223344', DATEADD(DAY, -85, @today), DATEADD(DAY, 5, @today), 1),
        (3, 3, N'Mehmet Kaya', N'05003334455', DATEADD(DAY, -177, @today), DATEADD(DAY, 3, @today), 1),
        (4, 4, N'Zeynep Arslan', N'05004445566', DATEADD(DAY, -40, @today), DATEADD(DAY, 325, @today), 1),
        (5, 1, N'Can Öztürk', N'05005556677', DATEADD(DAY, -45, @today), DATEADD(DAY, -15, @today), 1),
        (6, 2, N'Elif Şahin', N'05006667788', DATEADD(DAY, -120, @today), DATEADD(DAY, -30, @today), 0);
    SET IDENTITY_INSERT dbo.Members OFF;
END

IF NOT EXISTS (SELECT 1 FROM dbo.Attendance)
BEGIN
    SET IDENTITY_INSERT dbo.Attendance ON;
    INSERT INTO dbo.Attendance (AttendanceID, MemberID, CheckInTime, TurnstileGate) VALUES
        (1, 1, DATEADD(SECOND, -10800, @now), N'Ana Kapı - Turnike 1'),
        (2, 2, DATEADD(SECOND, -7200, @now), N'Ana Kapı - Turnike 2'),
        (3, 4, DATEADD(SECOND, -2700, @now), N'Ana Kapı - Turnike 1'),
        (4, 1, DATEADD(SECOND, -86400, @now), N'Ana Kapı - Turnike 1'),
        (5, 3, DATEADD(SECOND, -172800, @now), N'Ana Kapı - Turnike 2');
    SET IDENTITY_INSERT dbo.Attendance OFF;
END

IF NOT EXISTS (SELECT 1 FROM dbo.MemberPlans)
BEGIN
    SET IDENTITY_INSERT dbo.MemberPlans ON;
    INSERT INTO dbo.MemberPlans (PlanID, MemberID, FitnessGoal, PlanDetails, GeneratedDate) VALUES
        (1, 1, N'Kas Kütlesi Artırma', N'Pazartesi: Göğüs & Triceps | Çarşamba: Sırt & Biceps | Cuma: Bacak & Omuz (4x10 tekrar)', DATEADD(SECOND, -432000, @now)),
        (2, 2, N'Yağ Yakımı ve Kondisyon', N'Haftada 4 gün 30 dk HIIT kardiyo + tüm vücut devre antrenmanı (3x15 tekrar)', DATEADD(SECOND, -1036800, @now));
    SET IDENTITY_INSERT dbo.MemberPlans OFF;
END
GO

using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using FitTrack.Models;

namespace FitTrack.Data
{
    public class DashboardAnalytics
    {
        private readonly DatabaseHelper _db = DatabaseHelper.Instance;

        /// <summary>
        /// Ana Dashboard KPI kartları için tüm temel metrikleri tek sorguda getirir.
        /// </summary>
        public async Task<DashboardKpiModel> GetDashboardKpisAsync(int expiringThresholdDays = 7)
        {
            const string sql = @"
                SELECT
                    -- 1. Aktif ve süresi geçmemiş toplam üye sayısı
                    (SELECT COUNT(*) 
                     FROM dbo.Members 
                     WHERE IsActive = 1 AND EndDate >= CAST(GETDATE() AS DATE)) AS TotalActiveMembers,

                    -- 2. Önümüzdeki X gün içinde üyeliği bitecek hesaplar
                    (SELECT COUNT(*) 
                     FROM dbo.Members 
                     WHERE IsActive = 1 
                       AND EndDate BETWEEN CAST(GETDATE() AS DATE) 
                                       AND DATEADD(DAY, @Days, CAST(GETDATE() AS DATE))) AS ExpiringSoonMembers,

                    -- 3. Aktif görünen ama üyelik bitiş tarihi geçmiş hesaplar
                    (SELECT COUNT(*) 
                     FROM dbo.Members 
                     WHERE IsActive = 1 AND EndDate < CAST(GETDATE() AS DATE)) AS ExpiredMembers,

                    -- 4. Bugün turnikeden toplam giriş yapanlar
                    (SELECT COUNT(*) 
                     FROM dbo.Attendance 
                     WHERE CAST(CheckInTime AS DATE) = CAST(GETDATE() AS DATE)) AS TodayCheckIns,

                    -- 5. Son 2 saat içinde giriş yapan benzersiz üye sayısı (Anlık tesis yoğunluğu tahmini)
                    (SELECT COUNT(DISTINCT MemberID) 
                     FROM dbo.Attendance 
                     WHERE CheckInTime >= DATEADD(HOUR, -2, SYSDATETIME())) AS ActiveFacilityEstimate,

                    -- 6. Mevcut aktif aboneliklerin toplam paket değeri
                    (SELECT ISNULL(SUM(p.Price), 0)
                     FROM dbo.Members m
                     INNER JOIN dbo.Packages p ON m.PackageID = p.PackageID
                     WHERE m.IsActive = 1 AND m.EndDate >= CAST(GETDATE() AS DATE)) AS ActiveSubscriptionsRevenue;";

            var dt = await _db.ExecuteQueryAsync(sql, new SqlParameter("@Days", expiringThresholdDays));

            if (dt.Rows.Count == 0)
                return new DashboardKpiModel();

            DataRow row = dt.Rows[0];
            return new DashboardKpiModel
            {
                TotalActiveMembers = Convert.ToInt32(row["TotalActiveMembers"]),
                ExpiringSoonMembers = Convert.ToInt32(row["ExpiringSoonMembers"]),
                ExpiredMembers = Convert.ToInt32(row["ExpiredMembers"]),
                TodayCheckIns = Convert.ToInt32(row["TodayCheckIns"]),
                ActiveFacilityEstimate = Convert.ToInt32(row["ActiveFacilityEstimate"]),
                ActiveSubscriptionsRevenue = Convert.ToDecimal(row["ActiveSubscriptionsRevenue"])
            };
        }

        /// <summary>
        /// Dashboard alt panelinde veya uyarı listesinde süresi dolmak üzere olan üyeleri listeler.
        /// </summary>
        public async Task<DataTable> GetExpiringMembersListAsync(int days = 7)
        {
            const string sql = @"
                SELECT 
                    m.MemberID,
                    m.FullName,
                    m.PhoneNumber,
                    p.PackageName,
                    m.EndDate,
                    DATEDIFF(DAY, CAST(GETDATE() AS DATE), m.EndDate) AS DaysRemaining
                FROM dbo.Members m
                INNER JOIN dbo.Packages p ON m.PackageID = p.PackageID
                WHERE m.IsActive = 1
                  AND m.EndDate BETWEEN CAST(GETDATE() AS DATE) 
                                    AND DATEADD(DAY, @Days, CAST(GETDATE() AS DATE))
                ORDER BY m.EndDate ASC;";

            return await _db.ExecuteQueryAsync(sql, new SqlParameter("@Days", days));
        }

        /// <summary>
        /// Paketlere göre aktif üye dağılımını getirir (Özet tablo veya grafik için).
        /// </summary>
        public async Task<DataTable> GetPackageDistributionAsync()
        {
            const string sql = @"
                SELECT 
                    p.PackageName,
                    COUNT(m.MemberID) AS ActiveMemberCount,
                    ISNULL(SUM(CASE WHEN m.MemberID IS NOT NULL THEN p.Price END), 0) AS TotalValue
                FROM dbo.Packages p
                LEFT JOIN dbo.Members m 
                    ON p.PackageID = m.PackageID 
                   AND m.IsActive = 1 
                   AND m.EndDate >= CAST(GETDATE() AS DATE)
                GROUP BY p.PackageName
                ORDER BY ActiveMemberCount DESC;";

            return await _db.ExecuteQueryAsync(sql);
        }
    }
}
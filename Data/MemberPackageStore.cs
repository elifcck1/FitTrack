using System;
using System.Data;
using System.Data.SqlClient;
using FitTrack.Data;
using FitTrack.Core.Turnstile;

namespace FitTrack.DataAccess
{
    internal sealed class MemberPackageStore
    {
        private DatabaseHelper db { get { return DatabaseHelper.Instance; } }

        public DataTable GetMembers()
        {
            return db.ExecuteQuery(
                "SELECT m.MemberID, m.FullName, m.PhoneNumber, m.PackageID, p.PackageName, " +
                "m.StartDate, m.EndDate, m.IsActive FROM dbo.Members m " +
                "JOIN dbo.Packages p ON p.PackageID = m.PackageID ORDER BY m.FullName, m.MemberID;");
        }

        public DataTable GetPackages()
        {
            return db.ExecuteQuery("SELECT PackageID, PackageName, DurationDays, Price FROM dbo.Packages ORDER BY PackageName;");
        }

        public bool HasOtherMemberWithPhone(string phone, int? excludedId)
        {
            foreach (DataRow row in GetMembers().Rows)
            {
                if (excludedId.HasValue && (int)row["MemberID"] == excludedId.Value) continue;
                if (CheckInInputParser.NormalizePhone((string)row["PhoneNumber"]) == phone) return true;
            }
            return false;
        }

        public void SaveMember(int? id, string name, string phone, int packageId, DateTime start, DateTime end, bool active)
        {
            string sql = id.HasValue
                ? "UPDATE dbo.Members SET FullName=@Name, PhoneNumber=@Phone, PackageID=@PackageID, StartDate=@Start, EndDate=@End, IsActive=@Active WHERE MemberID=@ID;"
                : "INSERT INTO dbo.Members (FullName, PhoneNumber, PackageID, StartDate, EndDate, IsActive) VALUES (@Name,@Phone,@PackageID,@Start,@End,@Active);";
            var parameters = new System.Collections.Generic.List<SqlParameter>
            {
                new SqlParameter("@Name", SqlDbType.NVarChar, 100) { Value = name },
                new SqlParameter("@Phone", SqlDbType.NVarChar, 20) { Value = phone },
                new SqlParameter("@PackageID", SqlDbType.Int) { Value = packageId },
                new SqlParameter("@Start", SqlDbType.Date) { Value = start.Date },
                new SqlParameter("@End", SqlDbType.Date) { Value = end.Date },
                new SqlParameter("@Active", SqlDbType.Bit) { Value = active }
            };
            if (id.HasValue) parameters.Add(new SqlParameter("@ID", SqlDbType.Int) { Value = id.Value });
            db.ExecuteNonQuery(sql, parameters.ToArray());
        }

        // Keep attendance and training history attached to the member.
        public void DeleteMember(int id)
        {
            db.ExecuteNonQuery("UPDATE dbo.Members SET IsActive=0 WHERE MemberID=@ID;",
                new SqlParameter("@ID", SqlDbType.Int) { Value = id });
        }

        public void SavePackage(int? id, string name, int days, decimal price)
        {
            string sql = id.HasValue
                ? "UPDATE dbo.Packages SET PackageName=@Name, DurationDays=@Days, Price=@Price WHERE PackageID=@ID;"
                : "INSERT INTO dbo.Packages (PackageName, DurationDays, Price) VALUES (@Name,@Days,@Price);";
            var parameters = new System.Collections.Generic.List<SqlParameter>
            {
                new SqlParameter("@Name", SqlDbType.NVarChar, 100) { Value = name },
                new SqlParameter("@Days", SqlDbType.Int) { Value = days },
                new SqlParameter("@Price", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = price }
            };
            if (id.HasValue) parameters.Add(new SqlParameter("@ID", SqlDbType.Int) { Value = id.Value });
            db.ExecuteNonQuery(sql, parameters.ToArray());
        }

        public void DeletePackage(int id)
        {
            db.ExecuteNonQuery("DELETE FROM dbo.Packages WHERE PackageID=@ID;",
                new SqlParameter("@ID", SqlDbType.Int) { Value = id });
        }
    }
}

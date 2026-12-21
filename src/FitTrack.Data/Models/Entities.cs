using System;

namespace FitTrack.Models
{
    public class User
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; } // "Admin" veya "Staff"
    }

    public class Package
    {
        public int PackageID { get; set; }
        public string PackageName { get; set; }
        public int DurationDays { get; set; }
        public decimal Price { get; set; }
    }

    public class Member
    {
        public int MemberID { get; set; }
        public int PackageID { get; set; }
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; }

        // JOIN sorgularında göstermek için opsiyonel yardımcı alan
        public string PackageName { get; set; }
    }

    public class Attendance
    {
        public int AttendanceID { get; set; }
        public int MemberID { get; set; }
        public DateTime CheckInTime { get; set; }
        public string TurnstileGate { get; set; }
    }

    public class MemberPlan
    {
        public int PlanID { get; set; }
        public int MemberID { get; set; }
        public string FitnessGoal { get; set; }
        public string PlanDetails { get; set; }
        public DateTime GeneratedDate { get; set; }
    }

    public class DashboardKpiModel
    {
        public int TotalActiveMembers { get; set; }
        public int ExpiringSoonMembers { get; set; } // Önümüzdeki 7 gün içinde bitenler
        public int ExpiredMembers { get; set; }
        public int TodayCheckIns { get; set; }
        public int ActiveFacilityEstimate { get; set; } // Son 2 saatte giriş yapanlar (anlık yoğunluk tahmini)
        public decimal ActiveSubscriptionsRevenue { get; set; }
    }
}
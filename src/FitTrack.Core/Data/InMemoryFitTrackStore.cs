using FitTrack.Core.Models;
using FitTrack.Core.Turnstile;

namespace FitTrack.Core.Data;

/// <summary>
/// Thread-safe in-memory implementation of both repositories. Used by the unit
/// tests and by the app's demo mode (no LocalDB needed). Data is lost on exit.
/// </summary>
public sealed class InMemoryFitTrackStore : ITurnstileRepository, IPlanRepository
{
    private readonly object _gate = new();
    private readonly List<Member> _members = new();
    private readonly List<AttendanceRecord> _attendance = new();
    private readonly List<MemberPlan> _plans = new();
    private int _nextAttendanceId = 1;
    private int _nextPlanId = 1;

    public InMemoryFitTrackStore(IEnumerable<Member>? members = null)
    {
        if (members is not null)
            _members.AddRange(members);
    }

    public void AddMember(Member member)
    {
        lock (_gate) _members.Add(member);
    }

    public IReadOnlyList<AttendanceRecord> Attendance
    {
        get { lock (_gate) return _attendance.ToList(); }
    }

    public Task<Member?> FindMemberByIdAsync(int memberId, CancellationToken ct = default)
    {
        lock (_gate) return Task.FromResult<Member?>(_members.FirstOrDefault(m => m.MemberId == memberId));
    }

    public Task<IReadOnlyList<Member>> FindMembersByPhoneAsync(string phone10, CancellationToken ct = default)
    {
        lock (_gate)
        {
            IReadOnlyList<Member> list = _members
                .Where(m => CheckInInputParser.NormalizePhone(m.PhoneNumber) == phone10)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<DateTime?> GetLastCheckInAsync(int memberId, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var times = _attendance.Where(a => a.MemberId == memberId).Select(a => (DateTime?)a.CheckInTime);
            return Task.FromResult(times.Max());
        }
    }

    public Task<AttendanceRecord> AddCheckInAsync(int memberId, DateTime checkInTime, string gate, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var member = _members.FirstOrDefault(m => m.MemberId == memberId)
                         ?? throw new InvalidOperationException($"FOREIGN KEY: member {memberId} does not exist.");
            var record = new AttendanceRecord
            {
                AttendanceId = _nextAttendanceId++,
                MemberId = memberId,
                MemberName = member.FullName,
                CheckInTime = checkInTime,
                TurnstileGate = gate,
            };
            _attendance.Add(record);
            return Task.FromResult(record);
        }
    }

    public Task<IReadOnlyList<AttendanceRecord>> GetRecentCheckInsAsync(int count, CancellationToken ct = default)
    {
        lock (_gate)
        {
            IReadOnlyList<AttendanceRecord> list = _attendance
                .OrderByDescending(a => a.CheckInTime).ThenByDescending(a => a.AttendanceId)
                .Take(count).ToList();
            return Task.FromResult(list);
        }
    }

    public Task<int> SavePlanAsync(int memberId, string fitnessGoal, string planDetailsJson, DateTime generatedDate, CancellationToken ct = default)
    {
        lock (_gate)
        {
            if (_members.All(m => m.MemberId != memberId))
                throw new InvalidOperationException($"FOREIGN KEY: member {memberId} does not exist.");
            var plan = new MemberPlan
            {
                PlanId = _nextPlanId++,
                MemberId = memberId,
                FitnessGoal = fitnessGoal,
                PlanDetails = planDetailsJson,
                GeneratedDate = generatedDate,
            };
            _plans.Add(plan);
            return Task.FromResult(plan.PlanId);
        }
    }

    public Task<IReadOnlyList<MemberPlan>> GetPlansForMemberAsync(int memberId, CancellationToken ct = default)
    {
        lock (_gate)
        {
            IReadOnlyList<MemberPlan> list = _plans
                .Where(p => p.MemberId == memberId)
                .OrderByDescending(p => p.GeneratedDate).ThenByDescending(p => p.PlanId)
                .ToList();
            return Task.FromResult(list);
        }
    }

    public Task<bool> DeletePlanAsync(int planId, CancellationToken ct = default)
    {
        lock (_gate) return Task.FromResult(_plans.RemoveAll(p => p.PlanId == planId) > 0);
    }

    /// <summary>Synthetic members covering every turnstile case (all names are fictional).</summary>
    public static InMemoryFitTrackStore WithSampleData(DateTime today)
    {
        today = today.Date;
        return new InMemoryFitTrackStore(new[]
        {
            new Member { MemberId = 1, PackageId = 2, FullName = "Ahmet Yılmaz", PhoneNumber = "0532 111 22 33", StartDate = today.AddDays(-20), EndDate = today.AddDays(70), IsActive = true, PackageName = "Quarterly" },
            new Member { MemberId = 2, PackageId = 1, FullName = "Ayşe Demir", PhoneNumber = "05421112233", StartDate = today.AddDays(-27), EndDate = today.AddDays(3), IsActive = true, PackageName = "Monthly" },
            new Member { MemberId = 3, PackageId = 1, FullName = "Mehmet Kaya", PhoneNumber = "+90 555 000 11 22", StartDate = today.AddDays(-40), EndDate = today.AddDays(-10), IsActive = true, PackageName = "Monthly" },
            new Member { MemberId = 4, PackageId = 3, FullName = "Zeynep Arslan", PhoneNumber = "0533 444 55 66", StartDate = today.AddDays(-100), EndDate = today.AddDays(265), IsActive = false, PackageName = "Annual" },
            new Member { MemberId = 5, PackageId = 1, FullName = "Can Öztürk", PhoneNumber = "0544 777 88 99", StartDate = today.AddDays(5), EndDate = today.AddDays(35), IsActive = true, PackageName = "Monthly" },
            new Member { MemberId = 6, PackageId = 3, FullName = "Elif Şahin", PhoneNumber = "0530 999 00 11", StartDate = today.AddDays(-200), EndDate = today.AddDays(165), IsActive = true, PackageName = "Annual" },
            new Member { MemberId = 7, PackageId = 3, FullName = "Burak Şahin", PhoneNumber = "0530 999 00 11", StartDate = today.AddDays(-200), EndDate = today.AddDays(165), IsActive = true, PackageName = "Annual" },
        });
    }
}

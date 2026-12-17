using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Employee;
using LoqaHR.Services.Settings;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Dashboard
{
    /// <summary>
    /// The manager's home panel: his team today (who checked in, who not yet, who is on leave / off) and the team's
    /// leaves of the next 7 days. Every level under him by default (directOnly: his direct reports).
    /// </summary>
    public class MyTeamTodayService
    {
        private readonly AppDbContext _db;
        private readonly IAttendanceValidator _attendance;
        private readonly ITenantSettings? _settings;

        public MyTeamTodayService(AppDbContext db, IAttendanceValidator attendance, ITenantSettings? settings = null)
        {
            _db = db;
            _attendance = attendance;
            _settings = settings;
        }

        public async Task<ResponseDTO> GetAsync(int managerId, bool directOnly)
        {
            var hasTeam = await _db.Users.AnyAsync(u => u.ParentId == managerId && u.Status == UserStatus.Active);
            if (!hasTeam) return ResponseDTO.Succeeded(_data: new MyTeamTodayDto { HasTeam = false });

            var today = _settings == null
                ? DateTime.Now.Date
                : TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, (await _settings.CurrentAsync()).TimeZone()).Date;

            var rows = await _attendance.GetAttendanceDailyData(new AttendanceReportFilter
            {
                TransDate = today,
                ManagerId = managerId,
                DirectOnly = directOnly,
            });

            var people = rows.Select(r => new MyTeamPersonDto
            {
                UserId = r.Id,
                Name = r.WorkerName,
                Code = r.WorkerCodeID,
                ManagerName = r.ManagerName,
                Status = r.Status switch
                {
                    "OnLeave" => "OnLeave",
                    "OffDay" => "OffDay",
                    "Absence" => "NotCheckedIn",
                    _ => "Present",
                },
                CheckIn = string.IsNullOrEmpty(r.CheckInTime) ? null : r.CheckInTime,
                CheckOut = string.IsNullOrEmpty(r.CheckOutTime) ? null : r.CheckOutTime,
            }).ToList();

            // leaves starting in the next 7 days (approved or still waiting)
            var team = directOnly
                ? await _db.Users.Where(u => u.ParentId == managerId).Select(u => u.Id).ToListAsync()
                : (await OrgHierarchy.SubordinateIdsAsync(_db, managerId)).ToList();
            var until = today.AddDays(8);
            var leaves = await _db.LeaveRequests!.AsNoTracking()
                .Where(l => team.Contains(l.UserId) && l.FromDate >= today.AddDays(1) && l.FromDate < until
                    && (l.Status == RequestStatus.Approved || l.Status == RequestStatus.Pending) && l.IsCanceled != true)
                .OrderBy(l => l.FromDate)
                .Select(l => new MyTeamLeaveDto
                {
                    UserId = l.UserId,
                    Name = l.User.LastName,
                    LeaveType = l.LeaveType != null ? l.LeaveType.Name : null,
                    FromDate = l.FromDate,
                    ToDate = l.ToDate,
                    Approved = l.Status == RequestStatus.Approved,
                })
                .Take(30).ToListAsync();

            return ResponseDTO.Succeeded(_data: new MyTeamTodayDto
            {
                HasTeam = true,
                Date = today,
                Total = people.Count,
                Present = people.Count(p => p.Status == "Present"),
                NotCheckedIn = people.Count(p => p.Status == "NotCheckedIn"),
                OnLeave = people.Count(p => p.Status == "OnLeave"),
                OffDay = people.Count(p => p.Status == "OffDay"),
                People = people,
                UpcomingLeaves = leaves,
            });
        }
    }

    public class MyTeamTodayDto
    {
        public bool HasTeam { get; set; }
        public DateTime Date { get; set; }
        public int Total { get; set; }
        public int Present { get; set; }
        public int NotCheckedIn { get; set; }
        public int OnLeave { get; set; }
        public int OffDay { get; set; }
        public List<MyTeamPersonDto> People { get; set; } = new();
        public List<MyTeamLeaveDto> UpcomingLeaves { get; set; } = new();
    }

    public class MyTeamPersonDto
    {
        public int UserId { get; set; }
        public string? Name { get; set; }
        public string? Code { get; set; }
        public string? ManagerName { get; set; }
        /// <summary>Present / NotCheckedIn / OnLeave / OffDay.</summary>
        public string Status { get; set; } = "";
        public string? CheckIn { get; set; }
        public string? CheckOut { get; set; }
    }

    public class MyTeamLeaveDto
    {
        public int UserId { get; set; }
        public string? Name { get; set; }
        public string? LeaveType { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public bool Approved { get; set; }
    }
}

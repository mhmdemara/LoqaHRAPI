using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Services.Attendance;

namespace LoqaHR.Tests;

/// <summary>The daily attendance rows: one per employee, status from attendance / leave, team filter.</summary>
public class AttendanceDailyDataTests
{
    private static readonly DateTime Day = new(2026, 12, 14);

    private static AppUser U(int id, int? parent, string name) => new()
    {
        Id = id,
        ParentId = parent,
        UserName = $"u{id}",
        UniqueId = $"E{id}",
        FirstName = name,
        LastName = name,
        Status = UserStatus.Active,
        ReceiveAttendanceNotification = true,
        TenantId = TestDb.Tenant,
    };

    private static async Task<AttendanceValidator> Seed()
    {
        var db = TestDb.Create();
        // 1 manages 2 and 3; 3 manages 4; 5 is in another team
        db.Users.AddRange(U(1, null, "Boss"), U(2, 1, "Present"), U(3, 1, "OnLeave"), U(4, 3, "Absent"), U(5, null, "Other"));
        var att = new AttendanceModel
        {
            EmployeeId = 2,
            CheckInTime = Day.AddHours(8),
            CheckOutTime = Day.AddHours(16).AddMinutes(30),
            Status = AttendanceStatus.CheckedOut,
            CreatedAt = Day.AddHours(8),
            TenantId = TestDb.Tenant,
        };
        db.Attendances!.Add(att);
        db.KeepCreatedAt(att);   // SaveChanges would stamp "now"
        db.LeaveRequests!.Add(new LeaveRequestModel { UserId = 3, FromDate = Day.AddDays(-1), ToDate = Day.AddDays(1), Status = RequestStatus.Approved, TenantId = TestDb.Tenant });
        db.LeaveRequests!.Add(new LeaveRequestModel { UserId = 4, FromDate = Day, ToDate = Day, Status = RequestStatus.Rejected, TenantId = TestDb.Tenant });
        await db.SaveChangesAsync();
        return new AttendanceValidator(db, null!, null!);
    }

    [Fact]
    public async Task The_whole_team_with_each_status()
    {
        var validator = await Seed();
        var rows = await validator.GetAttendanceDailyData(new AttendanceReportFilter { TransDate = Day, ManagerId = 1 });

        Assert.Equal(new[] { 2, 3, 4 }, rows.Select(r => r.Id).OrderBy(x => x));
        var byId = rows.ToDictionary(r => r.Id);
        Assert.Equal("CheckedOut", byId[2].Status);
        Assert.Equal("08:00", byId[2].CheckInTime);
        Assert.Equal("08:30", byId[2].WorkingHours);
        Assert.Equal("OnLeave", byId[3].Status);
        Assert.Equal("Absence", byId[4].Status);          // a rejected leave doesn't count
        Assert.Equal("OnLeave", byId[4].ManagerName);       // his direct manager is 3
        Assert.Equal("2026/12/14", byId[4].TransDate);
    }

    [Fact]
    public async Task Direct_reports_only()
    {
        var validator = await Seed();
        var rows = await validator.GetAttendanceDailyData(new AttendanceReportFilter { TransDate = Day, ManagerId = 1, DirectOnly = true });
        Assert.Equal(new[] { 2, 3 }, rows.Select(r => r.Id).OrderBy(x => x));
    }

    [Fact]
    public async Task Without_a_manager_everyone()
    {
        var validator = await Seed();
        var rows = await validator.GetAttendanceDailyData(new AttendanceReportFilter { TransDate = Day });
        Assert.Equal(5, rows.Count);
    }
}

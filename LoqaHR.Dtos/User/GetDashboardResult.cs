
using LoqaHR.Access.Dtos.API_Dtos.Schedule;
using LoqaHR.Access.Models;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.User
{
    public class GetDashboardResult
    {
        public string ScheduleTime { get; set; }
        public string BranchName { get; set; }

        public List<bool> ScheduleWeeks { get; set; }

        public int PresentDays { get; set; } = 0;

        public int HalfDays { get; set; } = 0;

        public int AbsentDays { get; set; } = 0;

        public int WeekOffDays { get; set; } = 0;

        public int OnLeaveDays { get; set; } = 0;

        public int AvailableLeaveCount { get; set; } = 0;


        public double Travelled { get; set; } = 0.0;


        public decimal Approved { get; set; } = 0;

        public decimal Pending { get; set; } = 0;

        public decimal Rejected { get; set; } = 0;
    }

    public class AttendanceUserDTO
    {
        public int? ScheduleId { get; set; }
        public ScheduleDTO? Schedule { get; set; }
        public List<BranchesDTO?> Branches { get; set; }
    }


    public class ScheduleDTO
    {
        public List<ScheduleLineDTO?> ScheduleLines { get; set; }

    }

    public class ScheduleLineDTO
    {
        public int ScheduleId { get; set; }

        public bool IsOffDay { get; set; } = false;

        public DayOfWeek DayOfWeekID { get; set; }
        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public TimeSpan? AutoCheckOutTime { get; set; }

    }
    public class BranchesDTO
    {
        public int id { get; set; }

        public double Latitude { get; set; }
        public double Longitude { get; set; }

    }

    public class UserBranchesDTO
    {
        public int Id { get; set; }
        [StringLength(120)]
        public string Name { get; set; }
        [StringLength(20)]
        public string ShortName { get; set; }

        public DateTime? CreatedAt { get; set; }
    }
    public class AppUserDTO
    {
        public int Id { get; set; }
        public int? LeaveTypeId { get; set; }

        public ICollection<UserBranchesDTO> Branches { get; set; }

        public ScheduleDto? Schedule { get; set; }

    }
        
}

using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Dtos.Schedule
{
    public class ScheduleVMDto : UpdateScheduleRequest
    {
        public bool MultiAttend { get; set; } = false;

        public string? WorkerName { get; set; }
        public int? CreatedBy { get; set; }

        public ScheduleStatus Status { get; set; }
        public List<AppUser>? Users { get; set; }
    }
    public class CreateScheduleRequest
    {
        public string Title { get; set; }
        public int EmployeeId { get; set; }
        public string Description { get; set; }

        public bool IsNightShift { get; set; } = false;
        public bool IsAutoCheckOutEnabled { get; set; } = false;

        public List<ScheduleLinesDTO>? ScheduleLines { get; set; }
    }

    public class UpdateScheduleRequest : CreateScheduleRequest
    {
        public int Id { get; set; }
    }

    public class ScheduleLinesDTO
    {
        public int? Id { get; set; }
        public int ScheduleId { get; set; }
        public bool IsOffDay { get; set; } = false;

        public DayOfWeek DayOfWeekID { get; set; }
        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public TimeSpan? AutoCheckOutTime { get; set; }

        /// <summary>Flexible start window in minutes (0 = fixed). Null keeps the current value on update.</summary>
        public int? FlexMinutes { get; set; }
    }

    public class AppUserDTO
    {
        public int Id { get; set; }
        public ScheduleVMDto Schedule { get; set; }
        public int AvailableLeaveCount { get; set; } = 0;
    }
}

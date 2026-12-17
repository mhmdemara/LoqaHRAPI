using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Attendance
{
    public class AttendanceDto
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }

        public string CheckInTime { get; set; }

        public string CheckOutTime { get; set; }

        public string Status { get; set; }

        public string WorkerName { get; set; }
        /// <summary>The employee's direct manager (the team he belongs to).</summary>
        public string? ManagerName { get; set; }

        public string WorkerCodeID { get; set; }

        public string WorkingHours { get; set; }

        public TimeSpan checkIn { get; set; }

        public TimeSpan CheckOut { get; set; }

        public TimeSpan WorkingHour { get; set; }

        //public string BranchName { get; set; }

        public string ApprovedBy { get; set; }

        public string ApprovedOn { get; set; }

        public string Date { get; set; }
    }

    public class UpdateStatusRequest
    {
        public string Status { get; set; }

        public int Accuracy { get; set; }

        public string Activity { get; set; }

        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }

        public bool IsMock { get; set; } = false;

        public int? BatteryPercentage { get; set; }

        public bool IsGPSOn { get; set; }

        public bool IsWifiOn { get; set; }

        public int SignalStrength { get; set; }
    }

    public class AttendanceTrackerDto
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }

        public string CheckInTime { get; set; }

        public string Status { get; set; }

        public string WorkerName { get; set; }

        public string WorkerCodeID { get; set; }

        [Display(Name = "Shift Start")]
        public TimeSpan? ShiftStartTime { get; set; } = new TimeSpan(0);



        [Display(Name = "ShiftEnd")]
        public TimeSpan? ShiftEndTime { get; set; } = new TimeSpan(24, 59, 59);

        public string Date { get; set; }
    }

    public class AttendanceToExcelDto
    {
        public int Id { get; set; }
        public string WorkerCodeID { get; set; }
        public string WorkerName { get; set; }
        /// <summary>The employee's direct manager (the team he belongs to).</summary>
        public string? ManagerName { get; set; }

        public string BranchName { get; set; }

        public string DepartmentCode { get; set; }
        public string TransDate { get; set; }

        public string CheckInTime { get; set; }
        public string CheckOutTime { get; set; }
        public string WorkingHours { get; set; }
        public string Status { get; set; }

        public string BackGroundColor { get; set; } = "#F5EBE8";
        public string TextColor { get; set; } = "#000000";

    }
}

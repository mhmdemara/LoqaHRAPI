using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Attendance
{
    public class CheckInOutRequest : UserCurrenLocation
    {
        public string Status { get; set; }


        [StringLength(300)]
        public string? DeviceId { get; set; }
        public bool IsMock { get; set; } = false;

        public int? BatteryPercentage { get; set; }

        public bool IsLocationOn { get; set; }

        public bool IsWifiOn { get; set; }

        public int SignalStrength { get; set; }
    }

    public class UserCurrenLocation
    {
        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }
    }


    public class AttendanceOptions
    {
        public bool? AllowAdminAttendance { get; set; }
    }
}

using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.Attendance
{
    public class TimeSheet : BaseModel
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public int EmployeeShiftId { get; set; }

        public DateTime ActualIn { get; set; }
        public DateTime ActualOut { get; set; }

        public int LateMinutes { get; set; }
        public int EarlyLeaveMinutes { get; set; }
        public int OvertimeMinutes { get; set; }

        public AttendanceStatusEnum Status { get; set; }
    }

    public enum AttendanceStatusEnum
    {
        Present,
        Absent,
        MissingPunch,
        Holiday,
        Leave
    }
}

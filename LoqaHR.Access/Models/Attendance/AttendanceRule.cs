using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.Attendance
{
    public class AttendanceRule : BaseModel
    {
        public int Id { get; set; }
        public RuleTypeEnum Type { get; set; }
        public int ThresholdMinutes { get; set; }
        public string AppliesOn { get; set; } // Friday, Ramadan, NightShift
    }

    public enum RuleTypeEnum
    {
        Late,
        EarlyLeave,
        Overtime,
        Absence
    }
}

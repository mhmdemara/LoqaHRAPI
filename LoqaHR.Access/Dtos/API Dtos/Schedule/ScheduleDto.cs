using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Dtos.API_Dtos.Schedule
{
    public class ScheduleDto
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string Title { get; set; }
        public bool IsNightShift { get; set; } = false;
        public string? WorkerName { get; set; }
        public string? Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool MultiAttend { get; set; } = false;
        public ScheduleStatus Status { get; set; }
        public ScheduleWeekOff WeekOff { get; set; }

        public List<ScheduleLinesDto>? ScheduleLines { get; set; }

        /* public string ClientName { get; set; }
         public string Address { get; set; }
         public decimal Latitude { get; set; }
         public decimal Longitude { get; set; }*/
    }

    public class ScheduleLinesDto
    {
        public int Id { get; set; }
        public int ScheduleId { get; set; }

        public bool IsOffDay { get; set; } = false;

        public bool IsVirtualOffDay { get; set; } = false;
        public DayOfWeek DayOfWeekID { get; set; }
        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public int FlexMinutes { get; set; }

        //public bool IsNightShift { get; set; }
    }
}

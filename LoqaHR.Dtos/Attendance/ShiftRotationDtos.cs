namespace LoqaHR.Dtos.Attendance
{
    // ------------------------------------------------------------------ shift templates

    /// <summary>Times as "HH:mm".</summary>
    public class SaveShiftTemplate
    {
        public int? Id { get; set; }
        public string? Name { get; set; }
        public string? Code { get; set; }
        public string? StartTime { get; set; }
        public string? EndTime { get; set; }
        public int GraceMinutes { get; set; }
        public int FlexMinutes { get; set; }
        public string? AutoCheckOutTime { get; set; }
        public string? Color { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class ShiftTemplateDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Code { get; set; }
        public string StartTime { get; set; } = "";
        public string EndTime { get; set; } = "";
        public bool EndsNextDay { get; set; }
        public int GraceMinutes { get; set; }
        public int FlexMinutes { get; set; }
        public string? AutoCheckOutTime { get; set; }
        public string? Color { get; set; }
        public bool IsActive { get; set; }
        public int DurationMinutes { get; set; }
        public int UsedInRotations { get; set; }
    }

    // ------------------------------------------------------------------ rotations

    public class SaveShiftRotation
    {
        public int? Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int CycleDays { get; set; }
        public bool IsActive { get; set; } = true;

        /// <summary>One entry per day of the cycle, in order: a shift template id, or null for a day off.</summary>
        public List<int?>? Days { get; set; }
    }

    public class ShiftRotationDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public int CycleDays { get; set; }
        public bool IsActive { get; set; }
        public List<int?> Days { get; set; } = new();

        /// <summary>"M M N N - - - -" style summary (template codes, "-" = off).</summary>
        public string Pattern { get; set; } = "";
        public int WorkingDays { get; set; }
        public int ActiveAssignments { get; set; }
    }

    // ------------------------------------------------------------------ assignments

    public class SaveShiftAssignment
    {
        public int? Id { get; set; }

        /// <summary>Several employees at once on create; exactly one on update.</summary>
        public List<int>? UserIds { get; set; }
        public int RotationId { get; set; }

        /// <summary>yyyy-MM-dd</summary>
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }

        /// <summary>1-based day of the cycle the start date is on (as shown on screen).</summary>
        public int StartDay { get; set; } = 1;
    }

    public class ShiftAssignmentDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public int RotationId { get; set; }
        public string? RotationName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int StartDay { get; set; }
        public DateTime? GeneratedUntil { get; set; }
        public bool IsActive { get; set; }
    }

    // ------------------------------------------------------------------ roster

    public class RosterCellDto
    {
        public DateTime Date { get; set; }

        /// <summary>"07:00-15:00", null on a day off / no schedule.</summary>
        public string? Shift { get; set; }
        public string? Code { get; set; }
        public string? Color { get; set; }
        public bool IsOff { get; set; }
        public bool IsNight { get; set; }
        public bool FromRotation { get; set; }
    }

    public class RosterRowDto
    {
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public string? RotationName { get; set; }
        public List<RosterCellDto> Days { get; set; } = new();
    }
}

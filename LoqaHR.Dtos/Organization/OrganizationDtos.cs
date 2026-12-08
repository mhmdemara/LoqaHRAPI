namespace LoqaHR.Dtos.Organization
{
    // ---------------------------------------------------------------- departments

    public class CreateDepartment
    {
        public string Name { get; set; } = "";
        public string Code { get; set; } = "";
        public string? Description { get; set; }
        public int? ParentId { get; set; }
        public int? BusinessUnitId { get; set; }
        public int? ManagerUserId { get; set; }
        public string? CostCenterCode { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateDepartment : CreateDepartment
    {
        public int Id { get; set; }
    }

    /// <summary>Also the shape of Department/getAll for older clients (id, name, code, description, isActive).</summary>
    public class DepartmentDto : UpdateDepartment
    {
        public string? ParentName { get; set; }
        public string? BusinessUnitName { get; set; }
        public string? ManagerName { get; set; }
        /// <summary>Active employees whose DepartmentCode is this code.</summary>
        public int EmployeeCount { get; set; }
    }

    // ---------------------------------------------------------------- business units

    public class CreateBusinessUnit
    {
        public string Name { get; set; } = "";
        public string Code { get; set; } = "";
        public string? Description { get; set; }
        public int? ManagerUserId { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateBusinessUnit : CreateBusinessUnit
    {
        public int Id { get; set; }
    }

    public class BusinessUnitDto : UpdateBusinessUnit
    {
        public string? ManagerName { get; set; }
        public int EmployeeCount { get; set; }
    }

    // ---------------------------------------------------------------- job positions

    public class CreateJobPosition
    {
        public string Title { get; set; } = "";
        public string Code { get; set; } = "";
        public int? DepartmentId { get; set; }
        public int? ReportsToId { get; set; }
        public string? Grade { get; set; }
        public int Headcount { get; set; } = 1;
        public bool IsActive { get; set; } = true;
    }

    public class UpdateJobPosition : CreateJobPosition
    {
        public int Id { get; set; }
    }

    public class JobPositionDto : UpdateJobPosition
    {
        public string? DepartmentName { get; set; }
        public string? ReportsToTitle { get; set; }
        /// <summary>Active employees with this job title in this department.</summary>
        public int Filled { get; set; }
        public int Vacant => Math.Max(0, Headcount - Filled);
    }

    // ---------------------------------------------------------------- holidays

    public class CreateHoliday
    {
        public string Name { get; set; } = "";
        /// <summary>yyyy-MM-dd</summary>
        public DateTime Date { get; set; }
    }

    public class UpdateHoliday : CreateHoliday
    {
        public int Id { get; set; }
    }

    public class HolidayDto : UpdateHoliday
    {
    }

    // ---------------------------------------------------------------- org chart

    /// <summary>One person in the org chart; the tree is built from ManagerId (AppUser.ParentId).</summary>
    public class OrgChartNodeDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? JobName { get; set; }
        public string? DepartmentCode { get; set; }
        public string? DepartmentName { get; set; }
        public int? ManagerId { get; set; }
    }
}

using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.Organization
{
    /// <summary>
    /// A job / position in the structure (e.g. "HR Specialist" in HR, 3 seats).
    /// Headcount = approved seats; filled seats are counted from employees with the same job name and department.
    /// </summary>
    public class JobPositionModel : BaseModel
    {
        [Required, StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(60)]
        public string Code { get; set; } = string.Empty;

        public int? DepartmentId { get; set; }

        [ForeignKey(nameof(DepartmentId))]
        public DepartmentModel? Department { get; set; }

        /// <summary>Position this one reports to.</summary>
        public int? ReportsToId { get; set; }

        [ForeignKey(nameof(ReportsToId))]
        public JobPositionModel? ReportsTo { get; set; }

        [StringLength(40)]
        public string? Grade { get; set; }

        /// <summary>Approved seats.</summary>
        public int Headcount { get; set; } = 1;

        public bool IsActive { get; set; } = true;
    }
}

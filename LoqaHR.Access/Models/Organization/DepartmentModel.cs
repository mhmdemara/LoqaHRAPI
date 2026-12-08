using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.Organization
{
    /// <summary>
    /// Department of a company. Employees point at it by <see cref="Code"/>
    /// (AppUser.DepartmentCode, the same code the ERP sends).
    /// </summary>
    public class DepartmentModel : BaseModel
    {
        [Required, StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(60)]
        public string Code { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        /// <summary>Parent department (sub-departments / sections).</summary>
        public int? ParentId { get; set; }

        [ForeignKey(nameof(ParentId))]
        public DepartmentModel? Parent { get; set; }

        public int? BusinessUnitId { get; set; }

        [ForeignKey(nameof(BusinessUnitId))]
        public BusinessUnitModel? BusinessUnit { get; set; }

        /// <summary>Head of the department.</summary>
        public int? ManagerUserId { get; set; }

        /// <summary>Cost center / financial dimension code in the ERP.</summary>
        [StringLength(60)]
        public string? CostCenterCode { get; set; }

        public bool IsActive { get; set; } = true;
    }
}

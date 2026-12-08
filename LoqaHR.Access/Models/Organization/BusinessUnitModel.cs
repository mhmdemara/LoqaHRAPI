using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.Organization
{
    /// <summary>Business unit of a company. Employees point at it by <see cref="Code"/> (AppUser.BusinessUnitCode).</summary>
    public class BusinessUnitModel : BaseModel
    {
        [Required, StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(60)]
        public string Code { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        public int? ManagerUserId { get; set; }

        public bool IsActive { get; set; } = true;
    }
}

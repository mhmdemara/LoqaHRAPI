using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.RequestsType
{
    public class PermissionTypeModel : BaseModel
    {
        [Required(ErrorMessage = "Permission Type Name is required")]
        [MaxLength(60, ErrorMessage = "Name can't be longer than 60 characters")]
        public string Name { get; set; }

        public int MaxPerMonth { get; set; } = 0;
        public int MaxPerYear { get; set; } = 0;

        public TimeSpan MaxPerRequest { get; set; } = TimeSpan.Zero;
    }
}

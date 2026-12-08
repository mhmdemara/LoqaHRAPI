using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.HRModels
{
    public class HRMCoursesModel : BaseModel
    {
        [StringLength(10)]
        public string? CourseId { get; set; }

        [StringLength(50)]
        public string? Description { get; set; }
    }
}

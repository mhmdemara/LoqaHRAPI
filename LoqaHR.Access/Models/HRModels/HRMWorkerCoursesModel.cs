using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.HRModels
{

    public class HRMWorkerCoursesModel : BaseModel
    {
        [Display(Name = "Start Date Date")]
        public DateTime StartDate { get; set; }

        [Display(Name = "End Date Date")]
        public DateTime EndDate { get; set; }

        public int UserId { get; set; }

        public int CourseId { get; set; }

        [StringLength(50)]
        public string? Description { get; set; }

        [StringLength(60)]
        public string? Location { get; set; }


        //[StringLength(4)]
        //public string? CourseDataAreaId { get; set; }

        [ForeignKey("UserId")]
        public AppUser User { get; set; }
        [ForeignKey("CourseId")]
        public HRMCoursesModel Courses { get; set; }
    }
}

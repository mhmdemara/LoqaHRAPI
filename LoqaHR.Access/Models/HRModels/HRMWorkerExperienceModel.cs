using LoqaHR.Access.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.HRModels
{
    public class HRMWorkerExperienceModel : BaseModel
    {
        public bool AllowContactEmployer { get; set; }
        public DateTime StartDate { get; set; }
        [StringLength(120)]
        public string? URL { get; set; }

        [StringLength(60)]
        public string? Note { get; set; }

        [StringLength(60)]
        public string? EmployerLocation { get; set; }

        [StringLength(15)]
        public string? Phone { get; set; }

        public DateTime EndDate { get; set; }

        [StringLength(60)]
        public string? EmployerName { get; set; }

        [StringLength(60)]
        public string? EmployerPosition { get; set; }

        [ForeignKey(nameof(User))]
        [Display(Name = "Requested By")]
        public int UserId { get; set; }
        public AppUser User { get; set; }
    }
}

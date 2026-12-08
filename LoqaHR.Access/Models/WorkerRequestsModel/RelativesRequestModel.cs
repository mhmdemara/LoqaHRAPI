using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using LoqaHR.Access.Models.RequestsType;

namespace LoqaHR.Access.Models.WorkerRequestsModel
{
    public class RelativesRequestModel : BaseModel
    {
        [StringLength(120)]
        public string ProfessionType { get; set; }
        public DateTime RelativeBirthDate { get; set; }
        [StringLength(120)]
        public string RelationType { get; set; }
        [StringLength(300)]
        public string Name { get; set; } = "";
        [StringLength(60)]
        public string Nationality { get; set; }


        public GenderMaleFemale Gender { get; set; }

        [ForeignKey(nameof(User))]
        [Display(Name = "Requested By")]
        public int UserId { get; set; }
        public AppUser User { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedBy { get; set; }
        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }
    }
}

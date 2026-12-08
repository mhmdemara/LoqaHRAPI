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
    public class HRMWorkerSkillsModel : BaseModel
    {
        [Display(Name = "Rating Level Date Date")]
        public DateTime RatingLevelDate { get; set; }

        [Display(Name = "Person")]
        public int UserId { get; set; }

        [ForeignKey(nameof(CertifierUser)), Display(Name = "Certifier By")]
        public int? CertifierId { get; set; }

        [ForeignKey(nameof(RatingLevelExaminer)), Display(Name = "RatingLevelExaminer")]
        public int? RatingLevelExaminerID { get; set; }

        [ForeignKey(nameof(RatingLevel)), Display(Name = "Rating Level")]
        public int RatingLevelId { get; set; }


        [ForeignKey(nameof(Skill)), Display(Name = "Skill")]
        public int SkillID { get; set; }

        public HRMSkillLevelType RatingLevelType { get; set; }
        public int Experience { get; set; }
        public bool IsCertified { get; set; }

        public AppUser RatingLevelExaminer { get; set; }

        public AppUser CertifierUser { get; set; }

        [ForeignKey("UserId")]
        public AppUser User { get; set; }
        public HRMSkillsModel Skill { get; set; }

        public RatingLevelModel RatingLevel { get; set; }
    }
    public enum HRMSkillLevelType
    {
        Actual, Target
    }
}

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
    public class HRMWorkerCertificateModel : BaseModel
    {
        [MaxLength(60, ErrorMessage = "Name can't be longer than 60 characters")]
        public string? Note { get; set; }

        [Display(Name = "Issue Date")]
        public DateTime IssueDate { get; set; }

        [Display(Name = "Expiration Date")]
        public DateTime ExpirationDate { get; set; }

        [ForeignKey(nameof(User))]
        [Display(Name = "Requested By")]
        public int UserId { get; set; }

        [ForeignKey(nameof(CertificateType))]
        [Display(Name = "Certificate Type")]
        public int CertificateTypeID { get; set; }
        public AppUser User { get; set; }

        public HRMCertificateTypeModel CertificateType { get; set; }
    }
    public class HRMCertificateTypeModel : BaseModel
    {
        [MaxLength(60, ErrorMessage = "Name can't be longer than 60 characters")]
        public string Name { get; set; }

        public bool RequireRenewal { get; set; }

    }
}

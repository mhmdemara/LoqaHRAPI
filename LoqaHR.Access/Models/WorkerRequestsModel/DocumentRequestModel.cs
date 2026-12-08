using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.RequestsType;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.WorkerRequestsModel
{
    public class DocumentRequestModel : BaseModel
    {

        [Display(Name = "Requested On")]
        public DateTimeOffset RequestDate { get; set; }

        [ForeignKey(nameof(DocumentType))]
        public int DocumentTypeId { get; set; }
        [Display(Name = "Document Type")]
        public DocumentTypeModel? DocumentType { get; set; }
        public string? Remarks { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedBy { get; set; }
        public DocumentRequestStatus Status { get; set; }

        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }
        [ForeignKey(nameof(AppUser))]

        [Display(Name = "Requested By")]
        public int RequestedBy { get; set; }
        public AppUser? Employee { get; set; }

    }


}

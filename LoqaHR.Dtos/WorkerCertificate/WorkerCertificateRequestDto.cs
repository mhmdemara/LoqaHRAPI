using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.WorkerCertificate
{
    public class WorkerCertificateRequestDto
    {
        public int Id { get; set; }

        [MaxLength(60, ErrorMessage = "Name can't be longer than 60 characters")]
        public string? Note { get; set; }

        [Display(Name = "Issue Date")]
        public string IssueDate { get; set; }

        [Display(Name = "Expiration Date")]
        public string ExpirationDate { get; set; }

        public string WorkerName { get; set; }
        public string CertificateType { get; set; }

        public string CreatedOn { get; set; }
    }

    public class CreateWorkerCertificateRequest
    {
        [MaxLength(60, ErrorMessage = "Name can't be longer than 60 characters")]
        public string? Note { get; set; }

        [Display(Name = "Issue Date")]
        public string IssueDate { get; set; }

        [Display(Name = "Expiration Date")]
        public string ExpirationDate { get; set; }

        public int CertificateTypeID { get; set; }
    }
    public class UpdateWorkerCertificateRequest : CreateWorkerCertificateRequest
    {
        public int Id { get; set; }
    }
}


using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Client
{
    public class ClientDto
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Address { get; set; }

        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }

        public string? PhoneNumber { get; set; }

        public string? ContactPerson { get; set; }

        public string? Email { get; set; }

        public string? City { get; set; }

        public string CreatedAt { get; set; }

        public string Status { get; set; }
    }

    public class CreateUpdateRequest
    {
        public string? Name { get; set; }

        public string? Address { get; set; }

        public decimal Latitude { get; set; }

        public decimal Longitude { get; set; }

        public string? PhoneNumber { get; set; }

        public string? ContactPerson { get; set; }

        public decimal? Radius { get; set; }

        public string? Email { get; set; }

        public string? City { get; set; }
        public string? Remarks { get; set; }

        //public string Status { get; set; }

        //public List<SignBoardRequestModel>? SignBoardRequests { get; set; }
    }

    public class CustomerReceiptsDTO : UpdateCustomerReceipts
    {
        public string? CustomerName { get; set; }

        public string? CustID { get; set; }

        public string? EmployeeName { get; set; }
        public string? CompanyName { get; set; }

        public string? CompanyLogo { get; set; }

        public string? PaymModeName { get; set; }

        public bool Posted { get; set; }

    }
    public class CreateCustomerReceipts
    {
        public string TransDate { get; set; }
        public int? ClientId { get; set; }

        [MaxLength(60)]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        public decimal Amount { get; set; }

        [MaxLength(20)]
        public string? PaymMode { get; set; }
        public bool IsPrePayment { get; set; }

        //[Display(Name = "Approved By")]
        // public int? Approvedby { get; set; }
        //public bool Posted { get; set; }
    }
    public class UpdateCustomerReceipts : CreateCustomerReceipts
    {
        public int Id { get; set; }
    }
}

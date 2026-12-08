using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace LoqaHR.Access.Models.Customers
{
    public class CustomerReceipts : BaseModel
    {
        public DateTime TransDate { get; set; }
        public int? ClientId { get; set; }

        [MaxLength(60)]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        public decimal Amount { get; set; }

        [MaxLength(20)]
        public string? PaymMode { get; set; }
        public bool IsPrePayment { get; set; }

        [Display(Name = "Approved By")]
        public int? Approvedby { get; set; }
        public bool Posted { get; set; }

        [ForeignKey("ClientId")]
        public ClientModel Client { get; set; }

        [ForeignKey("PaymMode")]
        public MethodOfPayment MethodOfPay { get; set; }

        [ForeignKey("CreatedBy")]
        public virtual AppUser? app_User { get; set; }
    }
}

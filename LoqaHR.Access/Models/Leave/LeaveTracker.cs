using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.RequestsType;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.Leave
{
    public class LeaveTracker : BaseModel
    {
        [Display(Name = "Transaction Date")]
        public DateTime TransDate { get; set; }

        [Display(Name = "Days")]
        public decimal Days { get; set; }

        public bool IsOpeningBalance { get; set; }

        [Display(Name = "Leave Type")]
        public int LeaveTypeId { get; set; }

        
        [Display(Name = "Requested By")]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public AppUser User { get; set; }

        [ForeignKey("LeaveTypeId")]
        public LeaveTypeModel LeaveType { get; set; }
    }
}

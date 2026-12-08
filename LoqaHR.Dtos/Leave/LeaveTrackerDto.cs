

using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.WorkFlow;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Leave
{
    public class LeaveTrackerDto
    {
        public int? Id { get; set; }

        [Display(Name = "Transaction Date")]
        public DateTime TransDate { get; set; }

        [Display(Name = "Days")]
        public decimal Days { get; set; }

        public bool IsOpeningBalance { get; set; }

        [Display(Name = "Leave Type")]
        public int LeaveTypeId { get; set; }


        [Display(Name = "Requested By")]
        public int UserId { get; set; }
    }

}

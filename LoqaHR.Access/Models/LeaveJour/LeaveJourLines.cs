using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.RequestsType;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.LeaveJour
{
    public class LeaveJourLines : BaseModel
    {
        public int JourId { get; set; }

        [Display(Name = "Description"), StringLength(300)]
        public string Description { get; set; }

        [Display(Name = "Days")]
        public decimal Days { get; set; }

        public bool IsOpeningBalance { get; set; }

        [Display(Name = "Leave Type")]
        public int LeaveTypeId { get; set; }


        [Display(Name = "Requested By")]
        public int UserId { get; set; }

        

        [ForeignKey("JourId")]
        public LeaveJour JourHeader { get; set; }

        [ForeignKey("UserId")]
        public AppUser User { get; set; }

        [ForeignKey("LeaveTypeId")]
        public LeaveTypeModel LeaveType { get; set; }
    }
}

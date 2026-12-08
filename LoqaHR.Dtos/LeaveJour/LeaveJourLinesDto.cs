using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Dtos.LeaveJour
{
    public class LeaveJourLinesDto : CreateLeaveJourLinesDto
    {
    }

    public class CreateLeaveJourLinesDto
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

    }

    public class UpdateLeaveJourLinesDto : CreateLeaveJourLinesDto
    {
        public int Id { get; set; }
    }
}

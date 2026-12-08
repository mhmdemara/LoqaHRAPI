using LoqaHR.Access.Models.LeaveJour;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Dtos.LeaveJour
{
    public class LeaveJourDto : CreateLeaveJourDto
    {
    }

    public class CreateLeaveJourDto
    {
        [Display(Name = "Transaction Date")]
        public DateTime TransDate { get; set; }


        [Display(Name = "Description"), StringLength(300)]
        public string Description { get; set; }

       // public bool Posted { get; set; }

        public virtual List<CreateLeaveJourLinesDto> JourLines { get; set; }
    }

    public class UpdateLeaveJourDto : CreateLeaveJourDto
    {
        public int Id { get; set; }
    }
}

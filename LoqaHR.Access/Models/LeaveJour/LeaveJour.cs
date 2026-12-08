using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.LeaveJour
{
    public class LeaveJour : BaseModel
    {
        [Display(Name = "Transaction Date")]
        public DateTime TransDate { get; set; }


        [Display(Name = "Description") , StringLength(300)]
        public string Description { get; set; }

        public bool Posted { get; set; }

        public virtual List<LeaveJourLines> JourLines { get; set; }
    }
}

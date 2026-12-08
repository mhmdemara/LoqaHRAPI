using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models
{

    public class TimeKeeperModel : BaseModel
    {
        public int ScheduleID { get; set; }
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual AppUser AppUser { get; set; }

        [ForeignKey("ScheduleID")]
        public virtual ScheduleModel Schedule { get; set;}

    }

}

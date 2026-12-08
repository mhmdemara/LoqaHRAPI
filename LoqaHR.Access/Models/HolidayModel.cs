using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models
{
    public class HolidayModel : BaseModel
    {
        [StringLength(120)]
        public string Name { get; set; }

        public DateTime Date { get; set; }
    }
}

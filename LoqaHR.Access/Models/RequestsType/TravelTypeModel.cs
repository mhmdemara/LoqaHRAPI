using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.RequestsType
{
    public class TravelTypeModel : BaseModel
    {
        [Required(ErrorMessage = "Training Type Name is required")]
        [MaxLength(60, ErrorMessage = "Name can't be longer than 60 characters")]
        public string TravelTo { get; set; }

        [StringLength(20)]
        public string? TravelToERPCode { get; set; } = "";
    }
}
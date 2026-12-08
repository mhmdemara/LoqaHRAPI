using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models
{

    public class LetterTypeModel : BaseModel
    {

        [StringLength(120)]
        public string Name { get; set; }
    }

}

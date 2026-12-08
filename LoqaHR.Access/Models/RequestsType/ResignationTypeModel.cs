using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.RequestsType
{
    public class ResignationTypeModel : BaseModel
    {
        [StringLength(100)]
        public string Name { get; set; }
    }
}

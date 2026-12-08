using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using LoqaHR.Access.Models.RequestsType;

namespace LoqaHR.Access.Models.WorkerRequestsModel
{
    public class DimensionModel : BaseModelWithOutID
    {
        [Key ,Display(Name = "Dimension Code ID"),StringLength(60)]
        public string CodeID { get; set; }

        [Display(Name = "Dimension Name"), StringLength(120)]
        public string Name { get; set; }

       // public DimensionTypes DimensionType { get; set; }


    }
}

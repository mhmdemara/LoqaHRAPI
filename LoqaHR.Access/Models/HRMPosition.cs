using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models
{
    public class HRMPosition : BaseModel
    {

        [StringLength(120)]
        public string Name { get; set; }

        public int? AssignUserId { get; set; }

        public int? ParentId { get; set; }

        [ForeignKey("ParentId")]
        public virtual HRMPosition? ParentPosition { get; set; }
    }

}

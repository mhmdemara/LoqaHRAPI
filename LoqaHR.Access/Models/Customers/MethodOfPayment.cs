using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.Customers
{
    public class MethodOfPayment : BaseModelWithOutID
    {

        [Key ,MaxLength(20)]
        public string PaymMode { get; set; }
        [MaxLength(60)]
        public string? Description { get; set; }
    }
}

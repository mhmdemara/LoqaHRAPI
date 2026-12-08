using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Identity
{
    public class RefreshTokenModel 
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(450)]
        public string Username { get; set;}
        [MaxLength(128)]
        public string RefreshToken { get; set;} 
        public DateTime ExpirationDate { get; set;}
    }
}

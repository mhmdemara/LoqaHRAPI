using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models
{
    public class AnnouncementModel : BaseModel
    {
        [StringLength(200)]
        public string Title { get; set; }

        [StringLength(5000)]
        public string? Description { get; set; } = "";
        [StringLength(300)]
        public string? PictureURL { get; set; } = "";

        public bool HasDetails { get; set; } = true;

        public bool IsActive { get; set; } = true;

        public bool HasPublished { get; set; } = false;

        public bool? SendEmail { get; set; } = false;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Dtos.API_Dtos.Notification
{
    public class NotificationDto
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string? Image { get; set; }
        public bool IsViewed { get; set; }
        public int userId { get; set; }
        public string CreatedOn { get; set; }
        public int Id { get; set; }
        /// <summary>NotiTypeEnum name (Workflow, Leave, Attendance…): the client opens the matching screen.</summary>
        public string? Type { get; set; }
        /// <summary>Full time (UTC); CreatedOn keeps the old yyyy-MM-dd for older apps.</summary>
        public DateTime CreatedAt { get; set; }
    }
}

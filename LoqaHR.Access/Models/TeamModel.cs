using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.Chat;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models
{
    public class TeamModel : BaseModel
    {
        [MaxLength(100)]
        public string Name { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        public TeamStatus Status { get; set; }

        public int? TeamManagerID { get; set; } = null;

        public bool IsChatEnabled { get; set; } = true;

        public List<AppUser>? Users { get; set; }

        public List<ChatModel>? Chats { get; set; }
    }
}

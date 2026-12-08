using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.Chat
{
    public class ChatModel : BaseModel
    {

        [ForeignKey(nameof(Team))]
        public int TeamId { get; set; }

        public TeamModel Team { get; set; }

        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        public AppUser User { get; set; }

        public string Message { get; set; }

        public bool IsRead { get; set; } = false;
    }
}

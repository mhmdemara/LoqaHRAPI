using LoqaHR.Access.Models;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.ViewModels.Notification
{
    public class CreateNotificationVM
    {
        public bool IsSchedule { get; set; } = false;

        public DateTime? ScheduleTime { get; set; }

        public string Title { get; set; } = "Announcement";
        public string Message { get; set; }

        public NotificationTypeEnumVM Type { get; set; }

        [Display(Name = "Users")]
        public List<string>? UserId { get; set; }

        [Display(Name = "Teams")]
        public List<string>? TeamId { get; set; }

        public bool? SendEmail { get; set; } = false;

        public NotiTypeEnum MsgType { get; set; } = NotiTypeEnum.Announcement;
    }

    public class NotifyToModel
    {
        public string Email { get; set; }

        public string PhoneNumber { get; set; }

        public string PushToken { get; set; }


        public bool ReceiveNotification { get; set; }
    }
    public enum NotificationTypeEnumVM
    {
        All,
        Teams,
        Employees,
    }
}

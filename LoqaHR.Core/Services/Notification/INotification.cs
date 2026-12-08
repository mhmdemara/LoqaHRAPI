using LoqaHR.Core.Enum;
using LoqaHR.Core.SharedModels.Notification;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;

namespace LoqaHR.Core.Services.Notification
{
    public interface INotification
    {
        Task<List<AdminNotificationVM>> GetAdminNotifications(int skip = 0, int take = 10);

        Task<bool> PostLeaveRequest(int userId, NotiTypeEnum notificationType);
        

        Task<bool> UpdateLeaveStatus(int fromUserId, int toUserId, string status);

        Task<bool> PostExpenseRequest(int userId, string amount);

        Task<bool> UpdateExpenseStatus(int fromUserId, int toUserId, string amount, string status);

        Task<bool> PostCheckInOut(int userId, AttendanceNotificationType type);

        Task<bool> PostChatMessage(int userId, string message);

        Task<bool> SendGpsWarning(int userId, GpsStatusEnum status);
        Task<bool> SendPushNotification(int userId, string notificationTitle, NotiTypeEnum notificationType);
    }

    public enum AttendanceNotificationType
    {
        CheckIn,
        CheckOut,
    }

    public enum GpsStatusEnum
    {
        Off,
        On
    }
}

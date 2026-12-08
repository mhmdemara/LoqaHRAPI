using LoqaHR.Core.Enum;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.ViewModels.Notification;

namespace LoqaHR.Core.Services.PushNotification
{
    public interface IPushNotification
    {
        Task<bool> SetAsReaded(int? Id);

        Task<ResponseDTO> GetNotifications();

        Task<ResponseDTO> SendPushToUser(int usersId, string message, string title = "", NotiTypeEnum NotiTypeEnum = NotiTypeEnum.Announcement, bool SendEmail = false);

        Task<ResponseDTO> SendPushToTeam(int teamId, string message, string title = "", NotiTypeEnum NotiTypeEnum = NotiTypeEnum.Announcement, bool SendEmail = false);

        Task<ResponseDTO> SendPushToAll(string message, string title = "", NotiTypeEnum NotiTypeEnum = NotiTypeEnum.Announcement, bool SendEmail = false);
        Task<ResponseDTO> SendPushNotification(CreateNotificationVM vm);
        //Task<bool> SendMessage(NotiTypeEnum type, List<string> tokens, string message);

        //Task SendMessageToUser(int userId, string message, NotiTypeEnum type = NotiTypeEnum.Announcement);

        //Task SendChatMessageToTeam(int userId, int teamId, string message);

        //Task SendChatMessageToTeam(int teamId, string message, string? title = null);

        //Task SendPushToAdmin(string message, NotiTypeEnum NotiTypeEnum);
        Task<ResponseDTO> SendPushToList(NotificationTypeEnumVM type, List<string> targetListIds, string message, string title = "", NotiTypeEnum NotiTypeEnum = NotiTypeEnum.Announcement, bool SendEmail = false);

    }
}


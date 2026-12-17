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

        /// <summary>The user's inbox, newest first, a page at a time (Message = unread count).</summary>
        Task<ResponseDTO> InboxAsync(int pageIndex, int pageSize, bool unreadOnly);

        Task<int> UnreadCountAsync();

        /// <summary>Marks the user's own notifications read (the ids, or all). Returns how many changed.</summary>
        Task<int> MarkReadAsync(IReadOnlyCollection<int>? ids, bool all);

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


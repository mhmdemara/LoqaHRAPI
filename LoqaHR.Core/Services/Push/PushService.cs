using CorePush.Google;
using LoqaHR.Core.Enum;
using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.Models;

namespace LoqaHR.Core.Services.Push
{
    public class PushService : IPush
    {
        private readonly FcmSettings _fcmSettings;

        public PushService(FcmSettings fcmSettings)
        {
            _fcmSettings = fcmSettings;
        }

        public async Task<bool> SendMessage(NotiTypeEnum type, List<string> tokens, string message, string? title = "Self-Service" )
        {
            try
            {
                var fcm = new FcmSenderRepo(_fcmSettings);
                string MsgId = Guid.NewGuid().ToString();
                string Msgtype = GetTopic(type);
                foreach (var Newtoken in tokens)
                {
                    var payload = new
                    {
                        message = new
                        {
                            token = Newtoken,
                            notification = new
                            {
                                title = title ?? type.ToString(),
                                body = message
                            },
                            data = new Dictionary<string, string>
                                {
                                    { "id", MsgId },
                                    { "type",  Msgtype}
                                }
                        }
                    };
                    var result = await fcm.SendAsync(payload);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        private string GetTopic(NotiTypeEnum type)
        {
            switch (type)
            {
                case NotiTypeEnum.Announcement:
                    return "/topics/announcement";
                case NotiTypeEnum.Workflow:
                    return "/topics/workflow";
                case NotiTypeEnum.Chat:
                    return "/topics/chat";
                case NotiTypeEnum.Attendance:
                    return "/topics/attendance";
                case NotiTypeEnum.Leave:
                    return "/topics/leave";
                case NotiTypeEnum.Expense:
                    return "/topics/expense";
                case NotiTypeEnum.Conveyance:
                    return "/topics/conveyance";
                default:
                    return "/topics/default";
            }
        }
    }
}

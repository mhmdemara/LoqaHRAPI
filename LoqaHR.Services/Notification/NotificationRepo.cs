
using CorePush.Google;
using LoqaHR.Core.Services.Notification;
using LoqaHR.Core.Services.Push;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Dtos.API_Dtos.Notification;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.ViewModels.Notification;
using LoqaHR.Services.EmailSender;
using LoqaHR.Services.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Linq;
using Twilio.TwiML.Messaging;

namespace LoqaHR.Services.Notification
{
    public class NotificationRepo : IPushNotification
    {
        private readonly IPush _push;
        private readonly AppDbContext _context;
        /// <summary>
        /// private readonly IMapper _mapper;
        /// </summary>
        private readonly IAppEmailSender emailSender;
        protected readonly IHttpContextAccessor httpContext;
        public NotificationRepo(AppDbContext db, IPush push, IAppEmailSender _emailSender, IHttpContextAccessor _httpContext) //, IMapper mapper
        {
            _context = db;
            // _mapper = mapper;
            _push = push;
            emailSender = _emailSender;
            httpContext = _httpContext;
        }


        public async Task<ResponseDTO> GetNotifications()
        {
            var userid = httpContext.HttpContext.GetUserId();
            var data = await _context.Notifications.Where(n => n.ToUserId == userid).AsNoTracking().ToListAsync();
            List<NotificationDto> result = data.Select(nd => new NotificationDto
            {
                CreatedOn = nd.CreatedAt.ToString("yyyy-MM-dd"),
                Description = nd.Description,
                Image = nd.Image,
                IsViewed = nd.IsViewed,
                Title = nd.Title,
                userId = nd.ToUserId ?? 0,
            }).ToList();
            //_mapper.Map<List<NotificationDto>>(data);

            return ResponseDTO.Succeeded(_data: result);
        }



        public async Task<bool> SetAsReaded(int? Id)
        {
            var data = await _context.Notifications.AsNoTracking().FirstOrDefaultAsync(x => x.Id == Id);
            if (data == null)
                return false;

            data.IsViewed = true;
            data.UpdatedAt = DateTime.Now;
            _context.Update(data);
            await _context.SaveChangesAsync();

            return true;
        }

        /*
        public async Task SendMessageToUser(int userId, string message, NotiTypeEnum type = NotiTypeEnum.Announcement)
        {
            List<string> _tokens = new List<string>();
            var userDevice = await _context.UserDevices
                .FirstOrDefaultAsync(x => x.UserId == userId);

            if (userDevice != null && !string.IsNullOrEmpty(userDevice.Token))
            {
                _tokens.Add(userDevice.Token);
                await _push.SendMessage(type, _tokens, message);
            }
            NotificationModel notification = new NotificationModel();
            notification.Description = message;
            notification.ToUserId = userId;
            notification.Title = type.ToString();
            notification.UpdatedAt = notification.CreatedAt = DateTime.Now;
            await _context.AddAsync(notification);
            await _context.SaveChangesAsync();
        }

        public async Task SendChatMessageToTeam(int userId, int teamId, string message)
        {
            try
            {
                var users = await _context.Users
                    .Where(x => x.TeamId == teamId)
                    .Include(x => x.UserDevice)
                    .Select(x => new AppUser
                    {
                        FirstName = x.FirstName,
                        LastName = x.LastName,
                        UserDevice = x.UserDevice,
                    })
                    .ToListAsync();

                var userDevices = users
                    .Where(x => x.Id != userId)
                    .Select(x => x.UserDevice);


                if (users == null || userDevices == null || users.Count == 0) return;

                var fromUser = users.FirstOrDefault(x => x.Id == userId);

                if (fromUser == null) return;

                string token = string.Empty;
                var Tokens = userDevices
                    .Where(x => x != null && !string.IsNullOrEmpty(x.Token))
                    .Select(x => x.Token)
                    .ToList();

                if (string.IsNullOrEmpty(token)) return;

                await _push.SendMessage(NotiTypeEnum.Chat, Tokens, $"{fromUser.GetFullName()} sent {message}");
            }
            catch (Exception)
            {
            }
        }
        public async Task SendChatMessageToTeam(int teamId, string message, string? title = null)
        {
            try
            {
                var userDevices = await _context.Users
                    .Where(x => x.TeamId == teamId)
                    .Include(x => x.UserDevice)
                    .Select(x => x.UserDevice)
                    .ToListAsync();

                if (userDevices == null) return;

                string token = string.Empty;
                var Tokens = userDevices
                    .Where(x => x != null && !string.IsNullOrEmpty(x.Token))
                    .Select(x => x.Token)
                    .ToList();

                if (string.IsNullOrEmpty(token)) return;

                await _push.SendMessage(NotiTypeEnum.Chat, Tokens, message, title);
            }
            catch (Exception)
            {
            }
        }*/

        public async Task<ResponseDTO> SendPushToUser(int usersId, string message, string title = "", NotiTypeEnum NotiTypeEnum = NotiTypeEnum.Announcement, bool SendEmail = false)
        {
            List<string> targetListIds = new List<string>();
            targetListIds.Add(usersId.ToString());

            CreateNotificationVM newVM = new CreateNotificationVM();
            newVM.Type = NotificationTypeEnumVM.Employees;
            newVM.MsgType = NotiTypeEnum;
            newVM.Title = title;
            newVM.Message = message;
            newVM.UserId = targetListIds;
            newVM.IsSchedule = false;
            newVM.SendEmail = SendEmail;
            newVM.ScheduleTime = DateTime.UtcNow;


            var _result = await this.SendPushNotification(newVM);
            return _result;
        }
        public async Task<ResponseDTO> SendPushToAll(string message, string title = "", NotiTypeEnum NotiTypeEnum = NotiTypeEnum.Announcement, bool SendEmail = false)
        {
            CreateNotificationVM newVM = new CreateNotificationVM();
            newVM.Type = NotificationTypeEnumVM.All;
            newVM.MsgType = NotiTypeEnum;
            newVM.Title = title;
            newVM.Message = message;
            newVM.IsSchedule = false;
            newVM.SendEmail = SendEmail;
            newVM.ScheduleTime = DateTime.UtcNow;
            var _result = await this.SendPushNotification(newVM);
            return _result;
        }
        public async Task<ResponseDTO> SendPushToTeam(int teamId, string message, string title = "", NotiTypeEnum NotiTypeEnum = NotiTypeEnum.Announcement, bool SendEmail = false)
        {
            List<string> targetListIds = new List<string>();
            targetListIds.Add(teamId.ToString());

            CreateNotificationVM newVM = new CreateNotificationVM();
            newVM.Type = NotificationTypeEnumVM.Employees;
            newVM.MsgType = NotiTypeEnum;
            newVM.Title = title;
            newVM.Message = message;
            newVM.UserId = targetListIds;
            newVM.IsSchedule = false;
            newVM.SendEmail = SendEmail;
            newVM.ScheduleTime = DateTime.UtcNow;
            var _result = await this.SendPushNotification(newVM);
            return _result;
        }
        public async Task<ResponseDTO> SendPushToList(NotificationTypeEnumVM type, List<string> targetListIds, string message, string title = "", NotiTypeEnum NotiTypeEnum = NotiTypeEnum.Announcement, bool SendEmail = false)
        {
            CreateNotificationVM newVM = new CreateNotificationVM();
            newVM.Type = type;
            newVM.MsgType = NotiTypeEnum;
            newVM.Message = message;
            newVM.Title = title;
            if (type != NotificationTypeEnumVM.All)
            {
                if (type != NotificationTypeEnumVM.Employees)
                    newVM.UserId = targetListIds;
                else
                    newVM.TeamId = targetListIds;
            }
            newVM.IsSchedule = false;
            newVM.SendEmail = SendEmail;
            newVM.ScheduleTime = DateTime.UtcNow;
            var _result = await this.SendPushNotification(newVM);
            return _result;
        }

        public async Task<ResponseDTO> SendPushNotification(CreateNotificationVM vm)
        {
            try
            {
                var users = await GetTargetUsers(vm);

                if (!users.Any())
                    return ResponseDTO.Error("No users found");

                var pushTokens = users
                    .Where(x => !string.IsNullOrWhiteSpace(x.PushToken))
                    .Select(x => x.PushToken)
                    .Distinct()
                    .ToList();

                var emails = users
                    .Where(x => x.ReceiveNotification && !string.IsNullOrWhiteSpace(x.Email))
                    .Select(x => x.Email)
                    .Distinct()
                    .ToList();

                // Send Email (if exists)
                if (vm.SendEmail != null && vm.SendEmail == true && emails.Any())
                {
                    await emailSender.SendEmailAsync(
                        string.Join(",", emails),
                        "Self-Service Notification",
                        vm.Message,
                        IsBccEmail: true);
                }

                // Send Push (batching recommended if > 500)
                if (pushTokens.Any())
                {
                    foreach (var batch in pushTokens.Chunk(300))
                    {
                        await _push.SendMessage(vm.MsgType, batch.ToList(), vm.Message, vm.Title);
                    }
                }

                return ResponseDTO.Succeeded("Message Sent");
            }
            catch (Exception ex)
            {
                // log ex here
                return ResponseDTO.Error($"Exception {ex.Message}");
            }
        }

        private async Task<List<NotifyToModel>> GetTargetUsers(CreateNotificationVM vm)
        {
            switch (vm.Type)
            {
                case NotificationTypeEnumVM.All:
                    return await _context.UserDevices
                        .Where(x => !string.IsNullOrEmpty(x.Token))
                        .Select(x => new NotifyToModel
                        {
                            Email = x.app_User.Email,
                            PhoneNumber = x.app_User.PhoneNumber,
                            ReceiveNotification = x.app_User.ReceiveAttendanceNotification ?? true,
                            PushToken = x.Token
                        })
                        .AsNoTracking()
                        .ToListAsync();

                case NotificationTypeEnumVM.Teams:
                    var teamIds = vm.TeamId.Select(int.Parse).ToList();

                    return await _context.UserDevices
                        .Where(x => x.app_User.TeamId != null &&
                                    teamIds.Contains((int)x.app_User.TeamId) &&
                                    !string.IsNullOrEmpty(x.Token))
                        .Select(x => new NotifyToModel
                        {
                            Email = x.app_User.Email,
                            PhoneNumber = x.app_User.PhoneNumber,
                            ReceiveNotification = x.app_User.ReceiveAttendanceNotification ?? true,
                            PushToken = x.Token
                        })
                        .AsNoTracking()
                        .ToListAsync();

                case NotificationTypeEnumVM.Employees:
                    var userIds = vm.UserId.Select(int.Parse).ToList();

                    return await _context.Users
                        .Where(x => userIds.Contains(x.Id) &&
                                    x.UserDevice != null &&
                                    !string.IsNullOrEmpty(x.UserDevice.Token))
                        .Select(x => new NotifyToModel
                        {
                            Email = x.Email,
                            PhoneNumber = x.PhoneNumber,
                            ReceiveNotification = x.ReceiveAttendanceNotification ?? true,
                            PushToken = x.UserDevice.Token
                        })
                        .AsNoTracking()
                        .ToListAsync();

                default:
                    return new List<NotifyToModel>();
            }
        }
        /* public async Task<ResponseDTO> SendPushNotification(CreateNotificationVM vm)
         {
             try
             {
                 string tokens = string.Empty;
                 List<string> usersToken = new List<string>();
                 var _usersData = new List<NotifyToModel>();
                 string EmailList = "";
                 //var AllUsers = new AppUser();
                 switch (vm.Type)
                 {
                     case NotificationTypeEnumVM.All:
                         _usersData = await _context.UserDevices?.Include(d => d.app_User)
                        .Where(x => x.Token != null)
                        .Select(x => new NotifyToModel
                        {
                            Email = x.app_User.Email ?? "",
                            PhoneNumber = x.app_User.PhoneNumber ?? "",
                            ReceiveNotification = x.app_User.ReceiveAttendanceNotification ?? true,
                            PushToken = x.Token ?? ""
                        }).AsNoTracking().ToListAsync() ?? null;


                         break;
                     case NotificationTypeEnumVM.Teams:
                         var teamIds = vm.TeamId.Select(x => Convert.ToInt32(x)).ToList();
                         _usersData = await _context.UserDevices?.Include(d => d.app_User)
                        .Where(x => x.Token != null && x.app_User != null && x.app_User.TeamId != null && teamIds.Contains((int)x.app_User.TeamId))
                        .Select(x => new NotifyToModel
                        {
                            Email = x.app_User.Email,
                            PhoneNumber = x.app_User.PhoneNumber,
                            ReceiveNotification = x.app_User.ReceiveAttendanceNotification ?? true,
                            PushToken = x.Token
                        }).AsNoTracking().ToListAsync() ?? null;
                         break;
                     case NotificationTypeEnumVM.Employees:
                         var userIds = vm.UserId.Select(x => Convert.ToInt32(x)).ToList();

                         _usersData = await _context.Users
                            .Where(x => userIds.Contains(x.Id) && x.UserDevice != null && !string.IsNullOrEmpty(x.UserDevice.Token))
                            .Select(x => new NotifyToModel
                            {
                                Email = x.Email,
                                PhoneNumber = x.PhoneNumber,
                                ReceiveNotification = x.ReceiveAttendanceNotification ?? true,
                                PushToken = x.UserDevice.Token
                            }).AsNoTracking().ToListAsync();
                         break;
                     default:
                         break;
                 }
                 foreach (var dev in _usersData)
                 {
                     if (!string.IsNullOrEmpty(dev.PushToken))
                         usersToken.Add(dev.PushToken);
                     if (dev.ReceiveNotification == true && !string.IsNullOrEmpty(dev.Email))
                         EmailList += dev.Email + ",";
                 }

                 tokens = string.Join(",", usersToken);
                 if (!string.IsNullOrEmpty(tokens))
                 {
                     await emailSender.SendEmailAsync(EmailList, "Self-Service Notification", vm.Message, IsBccEmail: true);
                     var result = await _push.SendMessage(vm.MsgType, usersToken, vm.Message, vm.Title);
                 }

                 var _result = ResponseDTO.Succeeded("Message Sent");
                 return _result;
             }
             catch (Exception ex)
             {
                 return ResponseDTO.Error($"Exception {ex.Message}");
             }
         }*/

    }
}

using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.ViewModels.Notification;
using LoqaHR.Services.Notification;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class NotificationController : BaseController
    {
        private readonly IPushNotification _pushNotification;
        private readonly AppDbContext _context;
        public NotificationController(IPushNotification notification, AppDbContext context)
        {
            _pushNotification = notification;
            _context = context;
        }

        [HttpPost(APIRoutes.Notification.SetasRead)]
        public async Task<IActionResult> SetasRead([FromBody] int? Id)
        {
            if (Id == null)
                BadRequest("Id Required");

            var result = await _pushNotification.SetAsReaded(Id);
            if (!result)
                BadRequest("Invalid Id");
            var _result = ResponseDTO.Succeeded("Done",_data: result);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Notification.GetNotifications)]
        public async Task<IActionResult> GetNotifications()
        {
            var _result = await _pushNotification.GetNotifications();
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Notification.GetAdminNotifications)]
        [Authorize]
        public async Task<IActionResult> Index()
        {
            var notifications = await _context.Notifications
                .Select(x => new NotificationVM
                {
                    Id = x.Id,
                    CreatedAt = x.CreatedAt,
                    FromUserId = x.FromUserId,
                    Description = x.Description,
                    Title = x.Title,
                    Type = x.Type,
                }).AsNoTracking()
                .ToListAsync();
            var _result = ResponseDTO.Succeeded(_data: notifications);
            return Ok(_result);
        }


        [HttpPost(APIRoutes.Notification.CreateRequest)]
        [Authorize]
        public async Task<IActionResult> Create(CreateNotificationVM vm)
        {
           var _result =await _pushNotification.SendPushNotification(vm);
            return Ok(_result);
        }

    }
}

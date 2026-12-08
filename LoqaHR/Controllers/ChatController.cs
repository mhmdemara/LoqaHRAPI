using DocumentFormat.OpenXml.Office2010.Excel;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Chat;
using LoqaHR.Dtos.Dtos.Response;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoqaHRAPI.Controllers
{
    [ApiController, Authorize]
    public class ChatController : BaseController
    {
        private readonly AppDbContext _context;
        private readonly IPushNotification _pushNotification;

        public ChatController(AppDbContext context, IPushNotification pushNotification)
        {
            _context = context;
            _pushNotification = pushNotification;
        }

        [HttpPost(APIRoutes.Chat.PostChat)]
        public async Task<IActionResult> PostChat([FromBody] string message)
        {
            if (string.IsNullOrEmpty(message)) return BadRequest("Message is required");

            var user = await _context.Users
                .Select(x => new AppUser { Id = x.Id, TeamId = x.TeamId })
                .FirstOrDefaultAsync(x => x.Id == HttpContext.GetUserId());

            if (user == null) return BadRequest("Employee not found");

            if (user.TeamId == null) return BadRequest("Employee not attached to a team");

            ChatModel chat = new ChatModel();
            chat.UserId = user.Id;
            chat.TeamId = user.TeamId.Value;
            chat.Message = message;
            chat.CreatedAt = chat.UpdatedAt = DateTime.Now;

            await _context.AddAsync(chat);
            await _context.SaveChangesAsync();

            await _pushNotification.SendPushToTeam((int)user.TeamId, message, "Chat", NotiTypeEnum.Chat);
            var _result = ResponseDTO.Succeeded("Added", chat);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Chat.GetChats)]
        public async Task<IActionResult> GetChats(int skip = 0, int take = 10)
        {
            ChatResponse response = new ChatResponse();

            try
            {
                var userId = HttpContext.GetUserId();
                var users = await _context.Users
                    .Select(x => new AppUser { Id = x.Id, FirstName = x.FirstName, LastName = x.LastName, TeamId = x.TeamId })
                    .ToListAsync();

                var user = users.Where(x => x.Id == userId).FirstOrDefault();

                if (user == null) return BadRequest("Employee not found");

                if (user.TeamId == null) return BadRequest("Employee not attached to a team");

                var team = await _context.Teams.FirstOrDefaultAsync(x => x.Id == user.TeamId);

                if (team == null) return BadRequest("Invalid team");

                var chats = await _context.Chats
                    .Where(x => x.TeamId == user.TeamId)
                    .OrderByDescending(x => x.CreatedAt)
                    .Skip(skip)
                    .Take(take)
                    .ToListAsync();

                response.TeamName = team.Name;
                response.TeamId = team.Id;
                response.IsChatEnabled = team.IsChatEnabled;

                response.ChatItems = new List<ChatItem>();
                if (chats.Count() > 0)
                {
                    foreach (var chat in chats)
                    {
                        string? from = null;
                        string day = "Today";

                        if (userId != chat.UserId)
                        {
                            var frm = users.FirstOrDefault(x => x.Id == chat.UserId);
                            from = frm != null ? frm.GetFullName() : "";
                        }

                        if (chat.CreatedAt.Date == DateTime.Now.Date)
                        {
                            day = $"Today {chat.CreatedAt.ToString("hh:mm tt")}";

                        }
                        else if (chat.CreatedAt.Date == DateTime.Now.Date.AddDays(-1))
                        {
                            day = $"Yesterday {chat.CreatedAt.ToString("hh:mm tt")}";
                        }
                        else
                        {
                            day = chat.CreatedAt.ToString("dd/MM/yyyy hh:mm tt");
                        }

                        response.ChatItems.Add(new ChatItem
                        {
                            Id = chat.Id,
                            From = from,
                            Message = chat.Message,
                            CreatedAt = day
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest("Unable to get chats" + ex.StackTrace);
            }
            var _result = ResponseDTO.Succeeded("Added", response);
            return Ok(_result);
        }
    }
}

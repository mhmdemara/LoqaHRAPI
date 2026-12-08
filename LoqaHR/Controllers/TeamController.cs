using LoqaHR.Core.Restriction;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Chat;
using LoqaHR.Dtos.ViewModels.Employee;
using LoqaHR.Dtos.ViewModels.Team;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class TeamController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IRestriction _restriction;
        private readonly IPushNotification _pushNotification;

        private class ChatM
        {
            public bool IsActive { get; set; } = true;

            public List<ChatItem> ChatItems { get; set; }
        }

        private partial class ChatItem
        {
            public int Id { get; set; }

            public string From { get; set; }

            public string Message { get; set; }

            public string CreatedAt { get; set; }
        }

        public TeamController(AppDbContext context,
            UserManager<AppUser> userManager,
            IRestriction restriction,
            IPushNotification pushNotification)
        {
            _context = context;
            _userManager = userManager;
            _restriction = restriction;
            _pushNotification = pushNotification;
        }

        [HttpGet(APIRoutes.TeamsRoute.GetAll)]
        public async Task<IActionResult> Index()
        {
            var teams = await _context.Teams
                         .Include(x => x.Users)
                         .Select(x => new TeamVM
                         {
                             Id = x.Id,
                             Description = x.Description,
                             Name = x.Name,
                             UserCount = x.Users.Count()
                         })
                         .ToListAsync();

            var _result = ResponseDTO.Succeeded("Done", teams);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.TeamsRoute.GetChat)]
        public async Task<IActionResult> Chat(int? id)
        {
            var team = await _context.Teams.FindAsync(id);
            var _result = ResponseDTO.Succeeded("Done", team);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.TeamsRoute.GetChatDataAjax)]
        public async Task<IActionResult> GetChatDataAjax(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null) return NotFound();

            var users = await _context.Users
                .Select(x => new AppUser
                {
                    Id = x.Id,
                    FirstName = x.FirstName,
                    LastName = x.LastName
                }).ToListAsync();

            var chats = await _context.Chats
                .Where(x => x.TeamId == id)
                .OrderByDescending(x => x.CreatedAt)
                .Take(20)
                .ToListAsync();
            if (chats == null) return NotFound();

            ChatM chatModel = new ChatM();

            chatModel.ChatItems = new List<ChatItem>();
            foreach (var chat in chats)
            {
                string? from = null;
                if (Convert.ToInt32(userId) != chat.UserId)
                {
                    var user = users.FirstOrDefault(x => x.Id == chat.UserId);
                    from = user == null ? "User not found" : user.GetFullName();
                }

                chatModel.ChatItems.Add(new ChatItem
                {
                    CreatedAt = chat.CreatedAt.ToString(),
                    From = from,
                    Id = chat.Id,
                    Message = chat.Message
                });
            }
            var _result = ResponseDTO.Succeeded("Done", chatModel);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.TeamsRoute.GetUsersAjax)]
        public async Task<IActionResult> GetUsersAjax(int id)
        {
            var users = await _context.Users
                .Where(x => x.TeamId == id)
                .Select(x => new EmployeeVM
                {
                    Id = x.Id,
                    UserName = x.UserName,
                    FirstName = x.FirstName,
                    LastName = x.LastName,
                    PhoneNumber = x.PhoneNumber,
                    Address = x.Address,
                    Email = x.Email,
                    Gender = x.Gender,
                    Status = x.Status
                }).ToListAsync();
            var _result = ResponseDTO.Succeeded("Done", users);
            return Ok(_result);
        }

        [HttpPost(APIRoutes.TeamsRoute.SendMessage)]
        public async Task<IActionResult> SendMessage(int id, string message)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null) return NotFound();

            ChatModel chat = new ChatModel();
            chat.CreatedAt = chat.UpdatedAt = DateTime.Now;
            chat.UserId = Convert.ToInt32(userId);
            chat.Message = message;
            chat.TeamId = id;

            await _context.AddAsync(chat);
            await _context.SaveChangesAsync();


            await _pushNotification.SendPushToTeam(id, message , "Chat", NotiTypeEnum.Chat);

            var _result = ResponseDTO.Succeeded("Success", chat);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.TeamsRoute.GetByID)]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.Teams == null)
            {
                return NotFound();
            }

            var teamModel = await _context.Teams.FirstOrDefaultAsync(m => m.Id == id);
            if (teamModel == null)
            {
                return NotFound();
            }

            var _result = ResponseDTO.Succeeded("Success", teamModel);
            return Ok(_result);
        }


        // POST: Team/Create
        [HttpPost(APIRoutes.TeamsRoute.CreateNew)]
        public async Task<IActionResult> Create([FromBody] TeamModel teamModel)
        {
            var user = await _userManager.GetUserAsync(User);

            if (!await _restriction.CanCreateTeam(user.TenantId.Value))
            {
                return Ok(ResponseDTO.Error("You have reached your max limit, kindly upgrade the plan"));
            }

            teamModel.Status = LoqaHR.Access.Enum.TeamStatus.Active;
            teamModel.CreatedAt = teamModel.UpdatedAt = DateTime.Now;
            _context.Add(teamModel);
            await _context.SaveChangesAsync();
            var _result = ResponseDTO.Succeeded("Success", teamModel);
            return Ok(_result);
        }


        // POST: Team/Edit/5
        [HttpPost(APIRoutes.TeamsRoute.Update)]
        public async Task<IActionResult> Edit(int id, [FromBody] TeamModel teamModel)
        {
            if (id != teamModel.Id)
            {
                return NotFound();
            }
            try
            {
                teamModel.UpdatedAt = DateTime.Now;
                _context.Update(teamModel);
                await _context.SaveChangesAsync();
                var _result = ResponseDTO.Succeeded("Success", teamModel);
                return Ok(_result);
            }
            catch (Exception ex)
            {
                return Ok(ResponseDTO.Error(ex.Message + ex.InnerException?.Message));
            }
        }

        [HttpPost(APIRoutes.TeamsRoute.Delete)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.Teams == null)
            {
                return Ok(ResponseDTO.Error("Entity set 'AppDbContext.Teams'  is null."));
            }
            var teamModel = await _context.Teams.FindAsync(id);
            if (teamModel != null)
            {
                _context.Teams.Remove(teamModel);
            }

            await _context.SaveChangesAsync();
            var _result = ResponseDTO.Succeeded("Success", teamModel);
            return Ok(_result);
        }
    }
}

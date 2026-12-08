using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using System.Globalization;
using LoqaHR.Core.Services.Notification;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Todo;
using LoqaHR.Access.Models;

namespace LoqaHR.Services.Todo
{
    public class TodoRepo : ITodo
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;

        public TodoRepo(AppDbContext context,
            INotification notification)
        {
            _context = context;
            _notification = notification;
        }

        public async Task<ResponseDTO> CreateRequest(int userId, CreateTodoRequest request)
        {
            try
            {
                var _NewRequest = new TodoModel
                {
                    UserId = request.UserId,
                    TaskDate = DateTime.ParseExact(request.TaskDate.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    //CodeId = request.CodeId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    WorkflowState = WorkflowState.PendingApproval,
                    Notes = request.Notes,
                    IsCompleted = false,
                    IsApproved = false,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                };
                await _context.AddAsync(_NewRequest);
                await _context.SaveChangesAsync();
                await _notification.PostLeaveRequest(request.UserId, NotiTypeEnum.Todo);

                return ResponseDTO.Succeeded(_data: _NewRequest);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }

        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.TodoModel!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            if (request.WorkflowState == WorkflowState.PendingApproval)
            {
                _context.Remove(request);
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: request);
            }
            else
            {
                return ResponseDTO.Error("Record status not Pending!!");
            }
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateTodoRequest reqModel)
        {
            var request = await _context.TodoModel.FindAsync(reqModel.Id);
            if (request == null)
            {
                return ResponseDTO.Error("Can not Found the Request");
            }

            request.TaskDate = DateTime.ParseExact(reqModel.TaskDate.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            request.Notes = reqModel.Notes;
            request.UserId = reqModel.UserId;
            request.IsCompleted = false;
            request.IsApproved = false;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: request);

        }


        public async Task<ResponseDTO> UpdateStatus(int userId, int ReqId)
        {
            var request = await _context.TodoModel.FindAsync(ReqId);
            if (request == null || request.UserId != userId)
            {
                return ResponseDTO.Error("Can not Found the Request");
            }
            request.IsCompleted = true;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: request);

        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.TodoModel!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> GetRequests(int userId)
        {
            try
            {
                var requests = await _context.TodoModel!
                .Where(x => x.UserId == userId)
                .Select(x => new ToDoDto
                {
                    Id = x.Id,
                    TaskDate = x.TaskDate.ToString("yyyy-MM-dd"),
                    Notes = x.Notes,
                    IsCompleted = x.IsCompleted,
                    IsApproved = x.IsApproved,
                    CreatedOn = x.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    ApprovedBy = x.ApprovedBy.ToString(),

                    ApprovedOn = x.ApprovedOn != null ? x.ApprovedOn.Value.ToString("yyyy-MM-dd") : "-",
                }).ToListAsync();

                return ResponseDTO.Succeeded(_data: requests.OrderByDescending(c => c.TaskDate));
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }

    }
}

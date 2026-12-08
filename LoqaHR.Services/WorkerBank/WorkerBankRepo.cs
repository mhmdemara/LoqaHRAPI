using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Core.Services.Notification;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.WorkerBank;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;

namespace LoqaHR.Services.WorkerBank
{
    public class WorkerBankRepo : IWorkerBank
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;

        public WorkerBankRepo(AppDbContext context,
            INotification notification)
        {
            _context = context;
            _notification = notification;
        }

        public async Task<ResponseDTO> GetRequests(int userId)
        {
            var users = await _context.Users
                .Select(x => new AppUser { Id = x.Id, FirstName = x.FirstName, LastName = x.LastName })
                .ToListAsync();
            try
            {
                var requests = await _context.WorkerBank!
                .Where(x => x.UserId == userId)
                .Select(x => new WorkerBankDto
                {
                    Id = x.Id,
                    BankCodeID = x.BankCodeID,
                    IBAN = x.IBAN,
                    BankName = x.BankName,
                    IsApproved = x.IsApproved,
                    CreatedOn = x.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    ApprovedBy = x.ApprovedBy.ToString(),

                    ApprovedOn = x.ApprovedOn != null ? x.ApprovedOn.Value.ToString("yyyy-MM-dd") : "-",
                }).ToListAsync();

                return ResponseDTO.Succeeded(_data: requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }

        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.WorkerBank!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }
        public async Task<ResponseDTO> CreateRequest(int userId, CreateWorkerBankRequest request)
        {
            try
            {
                if(userId == 0 || userId == null)
                    return ResponseDTO.Error($"Can not found user id {userId}");
                var _NewRequest = new WorkerBankModel
                {
                    UserId = userId,
                    BankCodeID = request.BankCodeID,
                    BankName = request.BankName,
                    IBAN = request.IBAN,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    WorkflowState = WorkflowState.Approved,
                    IsApproved = true,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                };
                await _context.AddAsync(_NewRequest);
                await _context.SaveChangesAsync();
                await _notification.PostLeaveRequest(userId, NotiTypeEnum.WorkerBank);

                return ResponseDTO.Succeeded(_data: _NewRequest);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateWorkerBankRequest reqModel)
        {
            var request = await _context.WorkerBank.FindAsync(reqModel.Id);
            if (request == null)
            {
                return ResponseDTO.Error("Can not Found the Request");
            }
            request.IBAN = reqModel.IBAN;
            request.BankName = reqModel.BankName;
            request.BankCodeID = reqModel.BankCodeID;
            request.IsApproved = false;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded(_data: request);
        }
        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.WorkerBank!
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

    }
}

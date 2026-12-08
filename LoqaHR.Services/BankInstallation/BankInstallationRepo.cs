using LoqaHR.ERPIntegration.Model;
using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.BankInstallation;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.BankInstallation
{
    public class BankInstallationRepo : IBankInstallation
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IWorkflowEngineService _workflowEngine;

        public BankInstallationRepo(AppDbContext context,
            INotification notification,
            IWorkflowEngineService workflowEngine)
        {
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
        }
        public async Task<ResponseDTO> GetRequests(int userId)
        {
            var users = await _context.Users
                .Select(x => new AppUser { Id = x.Id, FirstName = x.FirstName, LastName = x.LastName })
                .ToListAsync();
            try
            {
                var requests = await _context.BankInstallation!
                .Where(x => x.UserId == userId || userId == 0)
                .Include(b => b.WorkerBank)
                .Include(x => x.User)
                .Select(x => new BankInstallationDto
                {
                    Id = x.Id,
                    RequestDate = x.RequestDate.ToString("yyyy-MM-dd"),
                    Notes = x.Notes,
                    WorkerCodeID = x.User != null ? x.User.UniqueId : "",
                    WorkerName = x.User != null ? x.User.EmplyeeName : "",
                    BankName = x.WorkerBank.BankName.ToString(),
                    IsApproved = x.IsApproved,
                    CreatedOn = x.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    WorkflowState = x.WorkflowState.ToString(),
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

        public async Task<ResponseDTO> GetERPBankInstallation()
        {
            try
            {
                var requests = await _context.BankInstallation!.Include(b => b.WorkerBank)
                .Where(x => x.WorkflowState == WorkflowState.Approved && x.IsIntegrated == false)

                .Select(x => new ERPBankInstallationDto
                {
                    RequestID = x.Id,
                    UserId = x.UserId,
                    BankId = x.WorkerBank.BankCodeID,
                    LetterTypeId = 0,
                    ToWhom = x.WorkerBank.BankName,
                    TransDate = x.RequestDate
                }).ToListAsync();

                return ResponseDTO.Succeeded(_data: requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.BankInstallation!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> CreateRequest(int userId, CreateBankInstallationRequest request)
        {
            try
            {
                var bankInstallationRequest = new BankInstallationModel
                {
                    UserId = userId,
                    BankID = request.BankId,
                    RequestDate = DateTime.ParseExact(request.RequestDate.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    WorkflowState = WorkflowState.PendingApproval,
                    Notes = request.Notes,
                    IsApproved = false,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                };
                await _context.AddAsync(bankInstallationRequest);
                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync("BankInstallationRequests", bankInstallationRequest.Id, userId, null);
                await _notification.SendPushNotification(userId, "BankInstallation request is submitted by", NotiTypeEnum.BankInstallation); // remember to update 

                return ResponseDTO.Succeeded(_data: bankInstallationRequest);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateBankInstallationRequest reqModel)
        {
            var request = await _context.BankInstallation.FindAsync(reqModel.Id);
            if (request == null)
            {
                return ResponseDTO.Error("Can not Found the Request");
            }

            request.RequestDate = DateTime.ParseExact(reqModel.RequestDate.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            request.Notes = reqModel.Notes;
            request.BankID = reqModel.BankId;
            request.IsApproved = false;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: request);

        }
        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.BankInstallation!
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

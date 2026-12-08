using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.Loan;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.Loan
{
    public class LoanRepo : ILoan
    {
        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IWorkflowEngineService _workflowEngine;

        public LoanRepo(AppDbContext context,
            INotification notification,
            IWorkflowEngineService workflowEngine)
        {
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
        }

        public async Task<ResponseDTO> CreateLoanRequest(int userId, CreateLoanRequest request)
        {

            try
            {
                var NewReq = new LoanRequestModel
                {
                    UserId = userId,
                    TransDate = DateTime.ParseExact(request.TransDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    LoanTypeId = request.LoanTypeId,
                    Amount = request.Amount,
                    DeductedAmount = request.DeductedAmount,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    Comments = request.Comments,
                    Status = RequestStatus.Pending,
                };


                await _context.AddAsync(NewReq);

                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync("LoanRequests", NewReq.Id, userId, null);
                await _notification.SendPushNotification(userId, "Loan request is submitted by", NotiTypeEnum.Loan); // remember to update 
                return ResponseDTO.Succeeded("Loan Request submitted", NewReq);
            }
            catch (Exception ex)
            {
                return new ResponseDTO
                {
                    Message = ex.Message + " " + ex.StackTrace
                };
            }
        }

        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.LoanRequests!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            _context.Remove(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded("Done", request);
        }

        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.LoanRequests!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> GetLoanRequests(int userId)
        {

            var users = await _context.Users
                .Select(x => new AppUser { Id = x.Id, FirstName = x.FirstName, LastName = x.LastName })
                .ToListAsync();

            try
            {
                var requests = await _context.LoanRequests!
                .Where(x => x.UserId == userId)
                .Include(x => x.LoanType)
                .Select(x => new LoanRequestDTO
                {
                    Id = x.Id,
                    TransDate = x.TransDate.ToString("dd/MM/yyyy"),
                    LoanType = x.LoanType.Name,
                    Comments = x.Comments,
                    Amount = x.Amount,
                    LoanPeriod = x.LoanPeriod,
                    RemainingAmount = x.Amount - 0,
                    DeductedAmount = x.DeductedAmount,
                    Status = x.Status.ToString(),
                    CreatedOn = x.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = x.ApprovedBy.ToString(),
                    ApprovedOn = x.ApprovedOn != null ? x.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",
                }).ToListAsync();
                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> GetLoanTypes()
        {
            var _recs = await _context.LoanType
                .Select(x => new LoanTypeDto
                { Id = x.Id, Name = x.Name })
                .ToListAsync();
            return ResponseDTO.Succeeded("Done", _recs);
        }

    }
}

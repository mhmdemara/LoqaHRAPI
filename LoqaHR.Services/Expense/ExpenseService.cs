using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.Clearance;
using LoqaHR.Dtos.Expense;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.Expense
{
    public class ExpenseService : IExpense
    {
        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IWorkflowEngineService _workflowEngine;
        private readonly IAuthentication _authentication;

        public ExpenseService(AppDbContext context,
            INotification notification,
            IWorkflowEngineService workflowEngine,
            IAuthentication authentication)
        {
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
            _authentication = authentication;
        }

        public async Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0)
        {
            try
            {

                var requests = await _context.ExpenseRequests
                                     .Where(x => x.Id == RequestID)
                                     .Include(x => x.User)
                                     .Include(x => x.ExpenseType)
                                     .Select(x => new
                                     {
                                         rec = x,
                                         Workflow = _context.WorkflowInstances
                                             .Where(w => w.TargetEntity == WorkFlowTypeName.ExpenseRequests && w.TargetEntityId == x.Id)
                                             .Select(w => new
                                             {
                                                 Instance = w,
                                                 Steps = w.Steps.ToList()
                                             })
                                             .FirstOrDefault()
                                     })
                                     .FirstOrDefaultAsync();


                if (requests == null)
                    return ResponseDTO.Error("Can not found this Record!!!");

               /* if (userId != 0)
                {
                    if (requests.rec.UserId != userId)
                        return ResponseDTO.Error("You can not see this Record!!!");
                }*/

                var steps = requests.Workflow?.Steps
                         .Select(s => new StepsDto
                         {
                             Id = s.StepId,
                             AssignedToUserId = s.AssignedToUserId,
                             AssignedToUserName = s.AssignedToUserId == null ? (s.AssignedRole ?? "HR") : _authentication.GetUserNameById(s.AssignedToUserId.Value),
                             RequesterUserId = s.RequesterUserId,
                             RequesterUserName = _authentication.GetUserNameById(s.RequesterUserId),
                             Comment = s.Comment,
                             ActionDate = s.ActionDate,
                             Status = s.Status
                         }).ToList();

                var results = new FirstExpenseRequestDto
                {
                    Id = requests.rec.Id,
                    WorkerCodeID = requests.rec.User != null ? requests.rec.User.UniqueId : "",
                    WorkerName = requests.rec.User != null ? requests.rec.User.EmplyeeName : "",
                    Date = requests.rec.ForDate.ToString("dd/MM/yyyy"),
                    Type = requests.rec.ExpenseType.Name,
                    CreatedAt = requests.rec.CreatedAt.ToString("dd/MM/yyyy"),
                    Status = requests.rec.Status.ToString(),
                    ActualAmount = requests.rec.Amount,
                    ApprovedAmount = requests.rec.ApprovedAmount,
                    // Additional fields
                    Steps = steps?.ToList()
                };

                return ResponseDTO.Succeeded("Done", results);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> CreateExpenseRequest(int userId, CreateExpenseRequest request)
        {
            DateTime date = DateTime.Now;
            try
            {
                date = DateTime.ParseExact(request.Date!, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return ResponseDTO.Error("Date parse failed");
            }
            var NewReq = new ExpenseRequestModel
            {
                Amount = Convert.ToDecimal(request.Amount.Value),
                ForDate = date,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                Status = RequestStatus.Pending,
                ExpenseTypeId = request.TypeId!.Value,
                Remarks = request.Comments,
                UserId = userId,
            };

            await _context.AddAsync(NewReq);
            await _context.SaveChangesAsync();

            var instance = await _workflowEngine.StartWorkflowAsync(WorkFlowTypeName.ExpenseRequests, NewReq.Id, userId, null);
            await _notification.PostExpenseRequest(userId, NewReq.Amount.ToString());

            return ResponseDTO.Succeeded("Expense request submitted", NewReq);
        }

        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.ExpenseRequests
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> DeleteExpenseRequest(int id)
        {
            var expenseRequest = await _context.ExpenseRequests.FindAsync(id);

            if (expenseRequest == null)
            {
                return ResponseDTO.Error("Request not exists");
            }

            _context.Remove(expenseRequest);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded(_data: expenseRequest);
        }

        public async Task<ResponseDTO> GetExpenseRequests(int userId)
        {
            List<ExpenseRequestDto> expenseRequests = new List<ExpenseRequestDto>();

            expenseRequests = await _context.ExpenseRequests
                 .Where(x => x.UserId == userId || userId == 0)
                 .OrderByDescending(x => x.CreatedAt)
                 .Include(x => x.ExpenseType)
                 .Take(20)
                 .Select(x => new ExpenseRequestDto
                 {
                     Id = x.Id,
                     WorkerCodeID = x.User != null ? x.User.UniqueId : "",
                     WorkerName = x.User != null ? x.User.EmplyeeName : "",
                     Date = x.ForDate.ToString("dd/MM/yyyy"),
                     Type = x.ExpenseType.Name,
                     ApprovedBy = string.Empty,
                     CreatedAt = x.CreatedAt.ToString("dd/MM/yyyy"),
                     Status = x.Status.ToString(),
                     ActualAmount = x.Amount,
                     ApprovedAmount = x.ApprovedAmount,
                 }).ToListAsync();

            return ResponseDTO.Succeeded(_data: expenseRequests);
        }

        public async Task<ResponseDTO> UpdateDocument(int requestId, string fileName)
        {
            var request = await _context.ExpenseRequests.FindAsync(requestId);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.ImgUrl = fileName;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: request);
        }

        public async Task<ResponseDTO> GetExpenseTypes()
        {
            var result = await _context.ExpenseTypes
                .Select(x => new ExpenseTypeDto
                {
                    Id = x.Id,
                    IsImgRequired = x.IsImgRequired,
                    Name = x.Name
                }).ToListAsync();
            return ResponseDTO.Succeeded(_data: result);
        }
    }
}

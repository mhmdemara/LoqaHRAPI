using LoqaHR.ERPIntegration.Model;
using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.Clearance;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.Clearance
{
    public class ClearanceRepo : IClearance
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IHttpContextAccessor _httpContxt;
        private readonly IWorkflowEngineService _workflowEngine;
        private readonly IAuthentication _authentication;
        private readonly LoqaHR.Services.Employee.IExitService? _exit;


        public ClearanceRepo(AppDbContext context,
            INotification notification,
            IHttpContextAccessor contextAccessor,
            IWorkflowEngineService workflowEngine,
            IAuthentication authentication,
            LoqaHR.Services.Employee.IExitService? exit = null)
        {
            _exit = exit;
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
            _authentication = authentication;
            _httpContxt = contextAccessor;
        }

        public async Task<ResponseDTO> CreateRequest(CreateClearanceRequest request)
        {
            try
            {
                var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(request.UserId);

                if (!isAuthorized)
                    return ResponseDTO.Error("Cannot submit a request on behalf of this user.");

                // knowledge transfer first: open handover tasks block the clearance (company setting Employee.ClearanceRequiresHandover)
                var handoverBlock = _exit == null ? null : await _exit.ClearanceBlockAsync(requesterId);
                if (handoverBlock != null)
                    return ResponseDTO.Error(handoverBlock);

                var clearanceRequest = new ClearanceRequestModel
                {
                    UserId = requesterId,
                    TransDate = DateTime.ParseExact(request.TransDate.ToString(), "dd/MM/yyyy", CultureInfo.InvariantCulture),//"yyyy-MM-dd"
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    WorkflowState = WorkflowState.PendingApproval,
                    Notes = request.Notes,
                    CreatedBy = createdBy,
                    UpdatedBy = createdBy,
                    EOSTransCodeId = request.EOSTransCodeId ?? "EOS",
                };
                await _context.AddAsync(clearanceRequest);
                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync(WorkFlowTypeName.ClearanceRequests, clearanceRequest.Id, requesterId, null);
                await _notification.SendPushNotification(requesterId, "Clearance request is submitted by", NotiTypeEnum.Clearance); // remember to update 


                return ResponseDTO.Succeeded("Created", _data: clearanceRequest);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }

        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.MZYClearance!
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

        public async Task<ResponseDTO> UpdateRequest(UpdateClearanceRequest reqModel)
        {
            var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(reqModel.UserId);

            if (!isAuthorized)
                return ResponseDTO.Error("Cannot Update a request on behalf of this user.");

            var request = await _context.MZYClearance.FindAsync(reqModel.Id);
            if (request == null)
            {
                return ResponseDTO.Error("Can not Found the Request");
            }

            request.TransDate = DateTime.ParseExact(reqModel.TransDate.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            request.Notes = reqModel.Notes;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = createdBy;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: request);

        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.MZYClearance!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }


        public async Task<ResponseDTO> GetAllRequestsERP()
        {
            try
            {
                var requests = await _context.MZYClearance!
                    .Include(x => x.User)
                    .OrderByDescending(o => o.TransDate)
                .Where(x => x.WorkflowState == WorkflowState.Approved && x.IsIntegrated == false)
                .Select(x => new ERPClearanceRequestDto
                {
                    TransDate = x.TransDate,
                    EosRequestCodeId = x.EOSTransCodeId,
                    SelfServiceID = x.Id,
                    UserId = x.UserId
                }).ToListAsync();

                return ResponseDTO.Succeeded(_data: requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }
        public async Task<ResponseDTO> GetRequests(int userId)
        {
            try
            {
                var requests = await _context.MZYClearance!
                    .Include(x => x.User)
                    .OrderByDescending(o => o.TransDate)
                .Where(x => x.UserId == userId)
                .Select(x => new ClearanceDto
                {
                    Id = x.Id,
                    TransDate = x.TransDate.ToString("yyyy-MM-dd"),
                    CodeId = x.CodeId,
                    Notes = x.Notes,
                    WorkerName = x.User.EmplyeeName,
                    WorkerCodeID = x.User.UniqueId,
                    EOSTransCodeId = x.EOSTransCodeId,
                    WorkflowState = x.WorkflowState.ToString(),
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

        public async Task<ResponseDTO> GetAllRequests()
        {
            //var users = await _context.Users
            //  .Select(x => new AppUser { Id = x.Id, FirstName = x.FirstName, LastName = x.LastName })
            //.ToListAsync();
            try
            {
                var checkrequests = _context.MZYClearance
                    .Include(x => x.User).AsQueryable();
                var requests = await checkrequests.OrderByDescending(o => o.TransDate).Select(x => new ClearanceDto
                {
                    Id = x.Id,
                    EmployeeID = x.UserId,
                    TransDate = x.TransDate.ToString("yyyy-MM-dd"),
                    CodeId = x.CodeId,
                    WorkerName = x.User.EmplyeeName,
                    WorkerCodeID = x.User.UniqueId,
                    Notes = x.Notes,
                    EOSTransCodeId = x.EOSTransCodeId,
                    WorkflowState = x.WorkflowState.ToString(),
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

        public async Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0)
        {
            try
            {

                var requests = await _context.MZYClearance
                                     .Where(x => x.Id == RequestID)
                                     .Include(x => x.User)
                                     .Select(x => new
                                     {
                                         rec = x,
                                         Workflow = _context.WorkflowInstances
                                             .Where(w => w.TargetEntity == WorkFlowTypeName.ClearanceRequests && w.TargetEntityId == x.Id)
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

                if (userId != 0)
                {
                    if (requests.rec.UserId != userId)
                        return ResponseDTO.Error("You can not see this Record!!!");
                }

                var steps = requests.Workflow?.Steps
                         .Select(s => new StepsDto
                         {
                             Id = s.StepId,

                             AssignedToUserId = s.AssignedToUserId,
                             AssignedToUserName = s.AssignedToUserId == null ? "" : _authentication.GetUserNameById(s.AssignedToUserId.Value),
                             RequesterUserId = s.RequesterUserId,
                             RequesterUserName = _authentication.GetUserNameById(s.RequesterUserId),
                             Comment = s.Comment,
                             ActionDate = s.ActionDate,
                             Status = s.Status
                         }).ToList();

                var results = new FirstClearanceDto
                {
                    Id = requests.rec.Id,
                    EmployeeID = requests.rec.UserId,
                    TransDate = requests.rec.TransDate.ToString("yyyy-MM-dd"),
                    CodeId = requests.rec.CodeId,
                    WorkerName = requests.rec.User.EmplyeeName,
                    WorkerCodeID = requests.rec.User.UniqueId,
                    Notes = requests.rec.Notes,
                    EOSTransCodeId = requests.rec.EOSTransCodeId,
                    WorkflowState = requests.rec.WorkflowState.ToString(),
                    CreatedOn = requests.rec.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    ApprovedBy = requests.rec.ApprovedBy.ToString(),
                    ApprovedOn = requests.rec.ApprovedOn != null ? requests.rec.ApprovedOn.Value.ToString("yyyy-MM-dd") : "-",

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

    }
}

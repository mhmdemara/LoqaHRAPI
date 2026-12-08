using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.Clearance;
using LoqaHR.Dtos.ExitVisa;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.ExitVisa
{
    public class ExitVisaRepo : IExitVisa
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IHttpContextAccessor _httpContxt;
        private readonly IWorkflowEngineService _workflowEngine;
        private readonly IAuthentication _authentication;


        public ExitVisaRepo(AppDbContext context,
            INotification notification,
            IWorkflowEngineService workflowEngine,
            IAuthentication authentication = null,
            IHttpContextAccessor httpContxt = null)
        {
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
            _authentication = authentication;
            _httpContxt = httpContxt;
        }

        public async Task<ResponseDTO> CreateExitVisaRequest(CreateExitVisaRequest request)
        {
            try
            {
                var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(request.UserId);

                if (!isAuthorized)
                    return ResponseDTO.Error("Cannot submit a request on behalf of this user.");

                var exitVisaRequest = new VisaExitRequestModel
                {
                    UserId = requesterId,
                    FromDate = DateTime.ParseExact(request.FromDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    ToDate = DateTime.ParseExact(request.ToDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    ExitVisaType = request.ExitVisaType,
                    ForPublicHolidy = request.ForPublicHolidy,
                    VacationCodeId = request.VacationCodeId ?? "Public",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    WorkflowState = WorkflowState.PendingApproval,
                    Notes = request.Notes ?? "",
                    CreatedBy = createdBy,
                    UpdatedBy = createdBy,
                    EOSTransCodeId = request.EOSTransCodeId,
                };
                await _context.AddAsync(exitVisaRequest);


                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync(WorkFlowTypeName.VisaExitRequests, exitVisaRequest.Id, requesterId, null);
                await _notification.SendPushNotification(requesterId, "Visa Exit request is submitted by", NotiTypeEnum.ExitVisa); // remember to update 

                return new ResponseDTO
                {
                    IsSuccess = true,
                    Data = exitVisaRequest
                };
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
            var request = await _context.MZYExitVisa!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            if (request.WorkflowState == WorkflowState.PendingApproval)
            {
                _context.Remove(request);
                await _context.SaveChangesAsync();
                return new ResponseDTO
                {
                    IsSuccess = true,
                };
            }
            else
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                    Message = "Record status not Pending!!"
                };
            }
        }

        public async Task<ResponseDTO> UpdateExitVisaRequest(UpdateExitVisaRequest reqModel)
        {
            var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(reqModel.UserId);

            if (!isAuthorized)
                return ResponseDTO.Error("Cannot Update a request on behalf of this user.");

            var request = await _context.MZYExitVisa.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.FromDate = DateTime.ParseExact(reqModel.FromDate.ToString(), "dd/MM/yyyy", CultureInfo.InvariantCulture);
            request.ToDate = DateTime.ParseExact(reqModel.ToDate.ToString(), "dd/MM/yyyy", CultureInfo.InvariantCulture);
            request.Notes = reqModel.Notes;
            request.ExitVisaType = reqModel.ExitVisaType;
            request.VacationCodeId = reqModel.VacationCodeId ?? "-";
            request.UpdatedAt = DateTime.Now;
            request.ForPublicHolidy = reqModel.ForPublicHolidy;
            request.UpdatedBy = createdBy;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return new ResponseDTO
            {
                IsSuccess = true,
            };

        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.MZYExitVisa!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> GetExitVisaRequests(int userId)
        {
            try
            {
                var requests = await _context.MZYExitVisa!
                .Where(x => x.UserId == userId || userId == 0)
                .Include(u => u.User)
                .OrderByDescending(o => o.UpdatedAt)
                .Select(x => new ExitVisaDto
                {
                    Id = x.Id,
                    WorkerCodeID = x.User != null ? x.User.UniqueId : "",
                    WorkerName = x.User != null ? x.User.FirstName : "",
                    FromDate = x.FromDate.ToString("dd/MM/yyyy"),
                    ToDate = x.ToDate.ToString(),
                    VacationCodeId = x.VacationCodeId,
                    ForPublicHolidy = x.ForPublicHolidy,
                    CodeId = x.CodeId ?? "",
                    //Notes = x.Notes,
                    ExitVisaType = x.ExitVisaType.ToString(),
                    WorkflowState = x.WorkflowState.ToString(),
                    CreatedOn = x.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = x.ApprovedBy.ToString() ?? "",
                    ApprovedOn = x.ApprovedOn != null ? x.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",
                }).ToListAsync();

                return new ResponseDTO
                {
                    IsSuccess = true,
                    Data = requests
                };
            }
            catch (Exception ex)
            {
                return new ResponseDTO
                {
                    Message = ex.Message + " " + ex.StackTrace
                };
            }
        }

        public async Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0)
        {
            try
            {
                var requests = await _context.MZYExitVisa
                                     .Where(x => x.Id == RequestID)
                                     .Include(x => x.User)
                                     .Select(x => new
                                     {
                                         rec = x,
                                         Workflow = _context.WorkflowInstances
                                             .Where(w => w.TargetEntity == WorkFlowTypeName.VisaExitRequests && w.TargetEntityId == x.Id)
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
                /*if (userId != 0)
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

                var results = new FirstExitVisaDto
                {
                    Id = requests.rec.Id,
                    WorkerCodeID = requests.rec.User != null ? requests.rec.User.UniqueId : "",
                    WorkerName = requests.rec.User != null ? requests.rec.User.EmplyeeName : "",
                    FromDate = requests.rec.FromDate.ToString("dd/MM/yyyy"),
                    ToDate = requests.rec.ToDate.ToString(),
                    VacationCodeId = requests.rec.VacationCodeId,
                    ForPublicHolidy = requests.rec.ForPublicHolidy,
                    CodeId = requests.rec.CodeId ?? "",
                    Notes = requests.rec.Notes,
                    ExitVisaType = requests.rec.ExitVisaType.ToString(),
                    WorkflowState = requests.rec.WorkflowState.ToString(),
                    CreatedOn = requests.rec.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = requests.rec?.ApprovedBy.ToString() ?? "",
                    ApprovedOn = requests.rec?.ApprovedOn != null ? requests.rec.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",

                    // Additional fields
                    Steps = steps?.ToList() ?? null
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

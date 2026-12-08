using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos;
using LoqaHR.Dtos.Clearance;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Resignation;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using LoqaHR.Services.Extensions;

namespace LoqaHR.Services.Resignation
{
    public class ResignationRepo : IResignation
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IWorkflowEngineService _workflowEngine;
        private readonly IHttpContextAccessor _httpContxt;
        private readonly IAuthentication _authentication;

        public ResignationRepo(AppDbContext context,
            INotification notification,
            IWorkflowEngineService workflowEngine,
            IHttpContextAccessor contextAccessor,
            IAuthentication authentication)
        {
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
            _authentication = authentication;
            _httpContxt = contextAccessor;
        }

        public async Task<ResponseDTO> CreateResignationRequest(CreateResignationRequest request)
        {

            try
            {
                var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(request.UserId);

                if (!isAuthorized)
                    return ResponseDTO.Error("Cannot submit a request on behalf of this user.");

                var NewReq = new ResignationRequestModel
                {
                    UserId = requesterId,
                    LastWorkingDate = DateTime.ParseExact(request.LastWorkingDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    ResignationTypeID = request.ResignationTypeID,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    Comments = request.Comments,
                    Status = RequestStatus.Pending,
                    CreatedBy = createdBy,
                    UpdatedBy = createdBy
                };


                await _context.AddAsync(NewReq);

                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync(WorkFlowTypeName.ResignationRequests, NewReq.Id, requesterId, null);
                await _notification.SendPushNotification(requesterId, "Resignation request is submitted by", NotiTypeEnum.Resignation); // remember to update 
                return ResponseDTO.Succeeded("Resignation Request submitted", NewReq);

            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.ResignationRequest!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            if (request.Status == RequestStatus.Pending)
            {
                _context.Remove(request);
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: request);
            }
            else
            return ResponseDTO.Error("Record status not Pending!!");
        }

        public async Task<ResponseDTO> UpdateResignationRequest(UpdateResignationRequest reqModel)
        {
            var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(reqModel.UserId);

            if (!isAuthorized)
                return ResponseDTO.Error("Cannot Update a request on behalf of this user.");

            var request = await _context.ResignationRequest.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.LastWorkingDate = DateTime.ParseExact(reqModel.LastWorkingDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            request.ResignationTypeID = reqModel.ResignationTypeID;
            request.UpdatedAt = DateTime.Now;
            request.Comments = reqModel.Comments;
            request.UpdatedBy = createdBy;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: request);
        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.ResignationRequest!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> GetResignationRequests(int userId = 0)
        {
            try
            {
                var requests =  _context.ResignationRequest!
                .Include(x => x.User)
                .Include(x => x.ResignationType)
                .Where(x => x.UserId == userId || userId == 0).AsQueryable();
                var finalReq = await requests
                .Select(x => new ResignationRequestDto
                {
                    Id = x.Id,
                    WorkerCodeID = x.User != null ? x.User.UniqueId : "",
                    WorkerName = x.User != null ? x.User.FirstName : "",
                    LastWorkingDate = x.LastWorkingDate.ToString("dd/MM/yyyy"),
                    ResignationType = x.ResignationType != null ? x.ResignationType.Name :"",
                    Comments = x.Comments,
                    WorkingDays = x.WorkingDays,
                    WorkingMonths = x.WorkingMonths,
                    WorkingYears = x.WorkingYears,
                    Status = x.Status.ToString(),
                    CreatedOn = x.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = x.ApprovedBy.ToString(),
                    ApprovedOn = x.ApprovedOn != null ? x.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",
                }).ToListAsync();

                return ResponseDTO.Succeeded("Done", finalReq);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0)
        {
            try
            {

                var requests = await _context.ResignationRequest
                                     .Where(x => x.Id == RequestID)
                                     .Include(x => x.User)
                                     .Select(x => new
                                     {
                                         rec = x,
                                         Workflow = _context.WorkflowInstances
                                             .Where(w => w.TargetEntity == WorkFlowTypeName.ResignationRequests && w.TargetEntityId == x.Id)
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

                var results = new FirstResignationRequestDto
                {
                    Id = requests.rec.Id,
                    WorkerCodeID = requests.rec.User != null ? requests.rec.User.UniqueId : "",
                    WorkerName = requests.rec.User != null ? requests.rec.User.FirstName : "",
                    LastWorkingDate = requests.rec.LastWorkingDate.ToString("dd/MM/yyyy"),
                    ResignationType = requests.rec.ResignationType != null ? requests.rec.ResignationType.Name : "",
                    Comments = requests.rec.Comments,
                    WorkingDays = requests.rec.WorkingDays,
                    WorkingMonths = requests.rec.WorkingMonths,
                    WorkingYears = requests.rec.WorkingYears,
                    Status = requests.rec.Status.ToString(),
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


        public async Task<ResponseDTO> GetRequestByUser(int? userId)
        {
            try
            {

                var requests = await _context.ResignationRequest
                                     //.Where(x => x.UserId == userId)
                                     .Include(x => x.User)
                                     .Select(x => new
                                     {
                                         rec = x,
                                         Workflow = _context.WorkflowInstances
                                             .Where(w => w.TargetEntity == WorkFlowTypeName.ResignationRequests && w.TargetEntityId == x.Id)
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

                var results = new FirstResignationRequestDto
                {
                    Id = requests.rec.Id,
                    WorkerCodeID = requests.rec.User != null ? requests.rec.User.UniqueId : "",
                    WorkerName = requests.rec.User != null ? requests.rec.User.FirstName : "",
                    LastWorkingDate = requests.rec.LastWorkingDate.ToString("dd/MM/yyyy"),
                    ResignationType = requests.rec.ResignationType != null ? requests.rec.ResignationType.Name : "",
                     
                    Comments = requests.rec.Comments,
                    WorkingDays = requests.rec.WorkingDays,
                    WorkingMonths = requests.rec.WorkingMonths,
                    WorkingYears = requests.rec.WorkingYears,
                    Status = requests.rec.Status.ToString(),
                    CreatedOn = requests.rec.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    ApprovedBy = requests.rec.ApprovedBy.ToString(),
                    ApprovedOn = requests.rec.ApprovedOn != null ? requests.rec.ApprovedOn.Value.ToString("yyyy-MM-dd") : "-",
                };

                return ResponseDTO.Succeeded("Done", results);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }
        public async Task<ResponseDTO> GetResignationTypes()
        {
            var requests = await _context.ResignationType
                .Select(x => new DropDownListDto
                { Id = x.Id, Name = x.Name })
                .ToListAsync();
            return ResponseDTO.Succeeded("Done", requests);
        }
    }
}

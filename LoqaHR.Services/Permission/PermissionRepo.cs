using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Permission;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.Permission
{
    public class PermissionRepo : IPermission
    {
        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IHttpContextAccessor _httpContxt;
        private readonly IWorkflowEngineService _workflowEngine;
        private readonly IAuthentication _authentication;

        public PermissionRepo(AppDbContext context,
            IHttpContextAccessor contextAccessor,
            INotification notification,
            IWorkflowEngineService workflowEngine,
            IAuthentication authentication)
        {
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
            _authentication = authentication;
            _httpContxt = contextAccessor;
        }

        public async Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0)
        {
            try
            {

                var requests = await _context.PermissionRequest
                                     .Where(x => x.Id == RequestID)
                                     .Include(x => x.User)
                                     .Include(x => x.PermissionType)
                                     .Select(x => new
                                     {
                                         rec = x,
                                         Workflow = _context.WorkflowInstances
                                             .Where(w => w.TargetEntity == WorkFlowTypeName.PermissionRequests && w.TargetEntityId == x.Id)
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

                var results = new FirstPermissionRequestDto
                {
                    Id = requests.rec.Id,
                    TransDate = requests.rec.TransDate.ToString("dd/MM/yyyy"),
                    FromTime = requests.rec.FromTime,
                    WorkerCodeID = requests.rec.User != null ? requests.rec.User.UniqueId : "",
                    WorkerName = requests.rec.User != null ? requests.rec.User.FirstName : "",
                    ToTime = requests.rec.ToTime,
                    Duration = requests.rec.Duration,
                    PermissionType = requests.rec.PermissionType.Name,
                    Comments = requests.rec.Comments,
                    Status = requests.rec.Status.ToString(),
                    CreatedOn = requests.rec.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = requests.rec.ApprovedBy.ToString(),
                    ApprovedOn = requests.rec.ApprovedOn != null ? requests.rec.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",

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

        public async Task<ResponseDTO> CreatePermissionRequest(CreatePermissionRequest request)
        {

            try
            {
                var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(request.UserId);

                if (!isAuthorized)
                    return ResponseDTO.Error("Cannot submit a request on behalf of this user.");

                DateTime ReqDate = DateTime.ParseExact(request.TransDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                TimeSpan startFrom = TimeSpan.ParseExact(request.FromTime, @"hh\:mm\:ss", CultureInfo.InvariantCulture);
                TimeSpan endTo = TimeSpan.ParseExact(request.ToTime, @"hh\:mm\:ss", CultureInfo.InvariantCulture);

                var checkValidation = await CheckPermissionValidation(requesterId, ReqDate, request.PermissionTypeID, startFrom, endTo);
                if (checkValidation == null || checkValidation.IsSuccess == false)
                {
                    return checkValidation;
                }
                var permissionRequest = new PermissionRequestModel
                {
                    UserId = requesterId,
                    TransDate = ReqDate,
                    FromTime = startFrom,
                    ToTime = endTo,
                    PermissionTypeID = request.PermissionTypeID,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    Comments = request.Comments,
                    Status = RequestStatus.Pending,
                    CreatedBy = createdBy,
                    UpdatedBy = createdBy
                };


                await _context.AddAsync(permissionRequest);

                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync(WorkFlowTypeName.PermissionRequests, permissionRequest.Id, requesterId, null);
                await _notification.SendPushNotification(requesterId, "Permission request is submitted by", NotiTypeEnum.Permission); // remember to update 

                return ResponseDTO.Succeeded("Done", request);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        private async Task<ResponseDTO> CheckPermissionValidation(int userId, DateTime RequestDate, int PermissionTypeID, TimeSpan _fromTime, TimeSpan _toTime, int? RequestID = 0)
        {


            var PerType = await _context.PermissionType.Where(t => t.Id == PermissionTypeID).FirstOrDefaultAsync();
            if (PerType == null)
            {
                return ResponseDTO.Error("Can not found Permission Type");
            }

            TimeSpan _diff = _toTime - _fromTime;

            if (PerType.MaxPerRequest != TimeSpan.Zero && _diff > PerType.MaxPerRequest)
                return ResponseDTO.Error($"Max Time Per Request is {PerType.MaxPerRequest}");

            DateTime monthStart = new DateTime(RequestDate.Year, RequestDate.Month, 1);
            int LastDayInMonth = DateTime.DaysInMonth(RequestDate.Year, RequestDate.Month);
            DateTime monthEnd = new DateTime(RequestDate.Year, RequestDate.Month, LastDayInMonth);

            var oldPermissionsForUser = await _context.PermissionRequest.Where(p => p.UserId == userId && p.PermissionTypeID == PermissionTypeID && (p.Id != RequestID || RequestID == 0)).ToListAsync();
            int count = oldPermissionsForUser.Where(o => o.TransDate >= monthStart && o.TransDate <= monthEnd).ToList().Count;

            if (PerType.MaxPerMonth > 0 && count > PerType.MaxPerMonth)
                return ResponseDTO.Error($"Max Request per month {PerType.MaxPerMonth}");

            DateTime YearStart = new DateTime(RequestDate.Year, 1, 1);
            DateTime endYear = new DateTime(RequestDate.Year, 12, 31);
            int Yearcount = oldPermissionsForUser.Where(o => o.TransDate >= YearStart && o.TransDate <= endYear).ToList().Count;
            if (PerType.MaxPerYear > 0 && Yearcount > PerType.MaxPerYear)
                return ResponseDTO.Error($"Max Request per Year {PerType.MaxPerYear}");

            return ResponseDTO.Succeeded();
        }
        public async Task DeleteRequest(int requestId)
        {
            var request = await _context.PermissionRequest!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            _context.Remove(request);
            await _context.SaveChangesAsync();
        }

        public async Task<ResponseDTO> UpdatePermissionRequest(UpdatePermissionRequest reqModel)
        {
            var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(reqModel.UserId);

            if (!isAuthorized)
                return ResponseDTO.Error("Cannot Update a request on behalf of this user.");

            var request = await _context.PermissionRequest.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }
            DateTime ReqDate = DateTime.ParseExact(reqModel.TransDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            TimeSpan startFrom = TimeSpan.ParseExact(reqModel.FromTime, @"hh\:mm\:ss", CultureInfo.InvariantCulture);
            TimeSpan endTo = TimeSpan.ParseExact(reqModel.ToTime, @"hh\:mm\:ss", CultureInfo.InvariantCulture);

            var checkValidation = await CheckPermissionValidation(requesterId, ReqDate, request.PermissionTypeID, startFrom, endTo, reqModel.Id);
            if (checkValidation == null || checkValidation.IsSuccess == false)
            {
                return checkValidation;
            }
            request.TransDate = ReqDate;
            request.FromTime = startFrom;
            request.ToTime = endTo;
            request.PermissionTypeID = reqModel.PermissionTypeID;
            request.UpdatedAt = DateTime.Now;
            request.Comments = reqModel.Comments;
            request.UpdatedBy = createdBy;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded("Done", request);

        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.PermissionRequest!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> GetPermissionRequests(int userId)
        {
            try
            {
                var requests = await _context.PermissionRequest!
                .Where(x => x.UserId == userId || userId == 0)
                .Include(x => x.PermissionType)
                .OrderByDescending(o => o.TransDate)
                .Select(x => new PermissionRequestDto
                {
                    Id = x.Id,
                    WorkerCodeID = x.User != null ? x.User.UniqueId : "",
                    WorkerName = x.User != null ? x.User.FirstName : "",
                    TransDate = x.TransDate.ToString("dd/MM/yyyy"),
                    FromTime = x.FromTime,
                    ToTime = x.ToTime,
                    Duration = x.Duration,
                    PermissionType = x.PermissionType.Name,
                    //Comments = x.Comments,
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

        public async Task<ResponseDTO> GetPermissionTypes()
        {
            var requests = await _context.PermissionType
                .Select(x => new PermissionTypeDto
                { Id = x.Id, Name = x.Name }).ToListAsync();
            return ResponseDTO.Succeeded("Done", requests);
        }
    }
}

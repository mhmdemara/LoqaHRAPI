using LoqaHR.ERPIntegration.Model;
using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Travel;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using LoqaHR.Services.Extensions;

namespace LoqaHR.Services.Travel
{
    public class TravelRepo : ITravel
    {

        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContxt;
        private readonly INotification _notification;
        private readonly IWorkflowEngineService _workflowEngine;
        private readonly IAuthentication _authentication;


        public TravelRepo(AppDbContext context,
            INotification notification,
            IHttpContextAccessor contextAccessor,
            IWorkflowEngineService workflowEngine, IAuthentication authentication)
        {
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
            _authentication = authentication;
            _httpContxt = contextAccessor;
        }


        public async Task<ResponseDTO> GetRequestById(int id, int UserId = 0)
        {
            try
            {

                var requests = await _context.TravelRequest!
                    .Where(x => x.Id == id)
                    .Include(x => x.TravelTo)
                    .Include(u => u.User)
                    .Select(x => new
                    {
                        Leave = x,
                        Workflow = _context.WorkflowInstances.Include(w => w.Steps).FirstOrDefault(w => w.TargetEntity == WorkFlowTypeName.TravelRequests && w.TargetEntityId == x.Id)
                    }).FirstOrDefaultAsync();

                if (requests == null)
                    return ResponseDTO.Error("Can not found this Record!!!");
                /* if (UserId != 0)
                 {
                     if (requests.Leave.UserId != UserId)
                         return ResponseDTO.Error("You can not see this Record!!!");
                 }*/
                var steps = requests.Workflow?.Steps
                         .Select(s => new StepsDto
                         {
                             Id = s.StepId,
                             AssignedToUserId = s.AssignedToUserId,
                             AssignedToUserName = s.AssignedToUserId == null ? (s.AssignedRole ?? "HR") : (_authentication.GetUserNameById(s.AssignedToUserId.Value) ?? "HR"),
                             RequesterUserId = s.RequesterUserId,
                             RequesterUserName = _authentication.GetUserNameById(s.RequesterUserId),
                             Comment = s.Comment,
                             ActionDate = s.ActionDate,
                             Status = s.Status
                         }).ToList();
                var results = new FirstTravelRequestDto
                {
                    Id = requests.Leave.Id,
                    TravelDate = requests.Leave.TravelDate.ToString("dd/MM/yyyy"),
                    WorkerCodeID = requests.Leave.User != null ? requests.Leave.User.UniqueId : "",
                    WorkerName = requests.Leave.User != null ? requests.Leave.User.EmplyeeName : "",
                    TravelTo = requests.Leave.TravelTo.TravelTo,
                    TravelDays = requests.Leave.TravelDays,
                    HouseReservation = requests.Leave.HouseReservation,
                    TicketReservation = requests.Leave.TicketReservation,
                    TravelToDate = requests.Leave.TravelToDate.ToString("dd/MM/yyyy"),
                    Comments = requests.Leave.Comments ?? "-",
                    Status = requests.Leave.Status.ToString(),
                    CreatedOn = requests.Leave.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = requests.Leave.ApprovedBy.ToString() ?? "-",
                    ApprovedOn = requests.Leave.ApprovedOn != null ? requests.Leave.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",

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

        public async Task<ResponseDTO> CreateTravelRequest(CreateTravelRequest request)
        {

            try
            {
                var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(request.UserId);

                if (!isAuthorized)
                    return ResponseDTO.Error("Cannot submit a request on behalf of this user.");

                var travelRequest = new TravelRequestModel
                {
                    UserId = requesterId,
                    TravelDate = DateTime.ParseExact(request.TravelDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    TravelToID = request.TravelToID,
                    //TravelDays = request.TravelDays,
                    TravelToDate = DateTime.ParseExact(request.TravelToDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    TicketReservation = request.TicketReservation,
                    HouseReservation = request.HouseReservation,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    Comments = request.Comments,
                    Status = RequestStatus.Pending,
                    CreatedBy = createdBy,
                    UpdatedBy = createdBy
                };


                await _context.AddAsync(travelRequest);

                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync(WorkFlowTypeName.TravelRequests, travelRequest.Id, requesterId, null);
                await _notification.SendPushNotification(requesterId, "Travel request is submitted by", NotiTypeEnum.Travel); // remember to update 
                return ResponseDTO.Succeeded(_data: request);

            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var executionStrategy = _context.Database.CreateExecutionStrategy();

            return await executionStrategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    var request = await _context.TravelRequest.FindAsync(requestId);
                    if (request == null)
                        return ResponseDTO.Error("Business Trip request not found");

                    // Update leave request
                    request.Status = RequestStatus.Cancelled;
                    request.UpdatedAt = DateTime.Now;

                    // Find and remove workflow instances
                    var workflowInstances = await _context.WorkflowInstances!
                        //.Include(c => c.Steps)
                        .FirstOrDefaultAsync(x => x.TargetEntityId == requestId &&
                                                 x.TargetEntity == WorkFlowTypeName.TravelRequests);

                    if (workflowInstances != null)
                    {
                        var WorkflowStepInstances = _context.WorkflowStepInstances!.Where(c => c.WorkflowInstanceId == workflowInstances.Id);
                        _context.RemoveRange(WorkflowStepInstances);
                        _context.Remove(workflowInstances);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return ResponseDTO.Succeeded(_data: request);
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    // Log the exception here
                    return ResponseDTO.Error($"Error cancelling Business Trip request: {ex.Message} - {ex.InnerException?.Message}");
                }
            });
        }

        public async Task<ResponseDTO> UpdateTravelRequest(UpdateTravelRequest reqModel)
        {
            var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(reqModel.UserId);

            if (!isAuthorized)
                return ResponseDTO.Error("Cannot Update a request on behalf of this user.");

            var request = await _context.TravelRequest.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.TravelDate = DateTime.ParseExact(reqModel.TravelDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);

            request.TravelToDate = DateTime.ParseExact(reqModel.TravelToDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            request.TicketReservation = request.TicketReservation;
            request.HouseReservation = request.HouseReservation;
            request.TravelToID = reqModel.TravelToID;
            //request.TravelDays = reqModel.TravelDays;
            request.UpdatedAt = DateTime.Now;
            request.Comments = reqModel.Comments;
            request.UpdatedBy = createdBy;
            _context.Update(request);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded(_data: request);

        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.TravelRequest!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }


        public async Task<ResponseDTO> GetERPTravelRequests()
        {
            try
            {
                var requests = await _context.TravelRequest!
                    .Include(x => x.TravelTo)
                .Where(x => x.Status == RequestStatus.Approved && x.IsIntegrated == false)

                .Select(x => new BusinessTripDto
                {
                    RequestID = x.Id,
                    UserId = x.UserId,
                    BusinessTripPlace = x.TravelTo.TravelToERPCode ?? "",
                    FromDate = x.TravelDate,
                    ToDate = x.TravelToDate,
                    Note = x.Comments
                }).ToListAsync();

                return ResponseDTO.Succeeded(_data: requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> GetTravelRequests(int userId, TravelFilter _serch = null)
        {
            try
            {
                string _serchTxt = _serch?.SearchProperty ?? "";

                var requestsData = _context.TravelRequest!
                    .Include(x => x.TravelTo)
                    .Include(x => x.User)
                .Where(x => x.UserId == userId || userId == 0).AsQueryable();

                if (!string.IsNullOrEmpty(_serchTxt))
                    requestsData = requestsData.Where(e => e.User != null && (
                       e.User.UniqueId != null && e.User.UniqueId.Contains(_serchTxt)
                    || e.User.FirstName != null && e.User.FirstName.Contains(_serchTxt)
                    || e.User.LastName != null && e.User.LastName.Contains(_serchTxt))
                    || (e.TravelTo != null && e.TravelTo.TravelTo != null && e.TravelTo.TravelTo.Contains(_serchTxt))).AsQueryable();

                if (_serch != null && _serch.TravelToID != null && _serch.TravelToID != 0)
                    requestsData = requestsData.Where(e => e.TravelToID == _serch.TravelToID).AsQueryable();

                int totalRecoreds = await requestsData.CountAsync();

                int pageSize = _serch?.PageSize ?? 100;
                int pageIndex = _serch?.PageIndex ?? 1;
                requestsData = requestsData.Skip((pageIndex - 1) * pageSize).Take(pageSize);

              var requests = await  requestsData.Select(x => new TravelRequestDto
                {
                    Id = x.Id,
                    TravelDate = x.TravelDate.ToString("dd/MM/yyyy"),
                    WorkerCodeID = x.User != null ? x.User.UniqueId : "",
                    WorkerName = x.User != null ? x.User.FirstName : "",
                    TravelTo = x.TravelTo.TravelTo,
                    TravelDays = x.TravelDays,
                    //Comments = x.Comments,
                    HouseReservation = x.HouseReservation,
                    TicketReservation = x.TicketReservation,
                    TravelToDate = x.TravelToDate.ToString("dd/MM/yyyy"),
                    Status = x.Status.ToString(),
                    CreatedOn = x.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = x.ApprovedBy.ToString() ?? "",
                    ApprovedOn = x.ApprovedOn != null ? x.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",
                }).ToListAsync();

                return ResponseDTO.Succeeded(_data: requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> GetTravelTypes()
        {
            var requests = await _context.TravelType
                .Select(x => new DropDownListDto
                { Id = x.Id, Name = x.TravelTo })
                .ToListAsync();

            return ResponseDTO.Succeeded("Done", requests);
        }
    }
}

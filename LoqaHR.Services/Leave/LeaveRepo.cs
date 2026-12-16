
using LoqaHR.ERPIntegration.Model;
using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Leave;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.ViewModels.Dashboard;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.ReviewBalances;
using LoqaHR.Services.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.Json;

namespace LoqaHR.Services.Leave
{
    public class LeaveRepo : ILeave
    {
        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IReviewBalances _balance;
        private readonly IWorkflowEngineService _workflowEngine;
        private readonly IAuthentication _authentication;
        protected readonly IHttpContextAccessor httpContext;

        public LeaveRepo(AppDbContext context,
            INotification notification, IReviewBalances balances, IWorkflowEngineService workflowEngine, IAuthentication authentication, IHttpContextAccessor _httpContext)
        {
            _context = context;
            _notification = notification;
            _balance = balances;
            _workflowEngine = workflowEngine;
            _authentication = authentication;
            httpContext = _httpContext;
        }
        public async Task<ResponseDTO> GetVacationBalance(LeaveFilter _serch)
        {
            var requestsData = _context.Users
                .Where(u => u.Status == UserStatus.Active && u.LeaveTypeId != null)
                .Include(v => v.LeaveType)
                .AsQueryable();

            string _serchTxt = _serch?.SearchProperty ?? "";

            if (!string.IsNullOrEmpty(_serchTxt))
                requestsData = requestsData.Where(e =>
                (e.UniqueId != null && e.UniqueId.Contains(_serchTxt)
                || e.FirstName != null && e.FirstName.Contains(_serchTxt)
                || e.LastName != null && e.LastName.Contains(_serchTxt))
                || (e.LeaveType != null && e.LeaveType.Name != null && e.LeaveType.Name.Contains(_serchTxt))).AsQueryable();

            var users = await requestsData.ToListAsync();

            var result = new List<LeaveBalanceDto>();
            DateTime _asofDate = _serch?.AsOfDate ?? DateTime.Now;
            foreach (var user in users)
            {
                int _LeaveTypeId = user.LeaveTypeId ?? 0;
                var balance = await _balance.GetVacationBalanceDays(user, _LeaveTypeId, _asofDate);

                result.Add(new LeaveBalanceDto
                {
                    Id = user.Id,
                    WorkerCodeID = user.UniqueId,
                    JoinDate = user.DateOfJoining?.ToString("yyyy-MM-dd") ?? "",
                    WorkerName = user.LastName,
                    LeaveBalance = balance
                });
            }

            return ResponseDTO.Succeeded("Leave request submitted", result);
        }


        public async Task<ResponseDTO> CreateLeaveRequest(CreateLeaveRequestWithFile request)
        {

            try
            {
                var (createdBy, requesterId, isAuthorized) = _authentication.CheckRequester(request.UserId);

                if (!isAuthorized)
                    return ResponseDTO.Error("Cannot submit a request on behalf of this user.");

                if (!DateTime.TryParseExact(request.FromDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var _startDate))
                    return ResponseDTO.Error("Invalid From Date format.");

                if (!DateTime.TryParseExact(request.ToDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var _EndDate))
                    return ResponseDTO.Error("Invalid To Date format.");

                // DateTime _startDate = DateTime.ParseExact(request.FromDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                //DateTime _EndDate = DateTime.ParseExact(request.ToDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);

                // 2️⃣ Validate Dates
                if (_EndDate < _startDate)
                    return ResponseDTO.Error("End Date must be greater than or equal to Start Date.");


                //  var overlappingLeave = await _context.LeaveRequests?.AsNoTracking()
                //    .FirstOrDefaultAsync(v => v.Status != RequestStatus.Cancelled && v.Status != RequestStatus.Rejected && v.UserId == userId && ((v.FromDate >= _startDate && v.FromDate <= _EndDate) || (v.ToDate >= _startDate && v.ToDate <= _EndDate))) ?? null;

                var overlappingLeave = await _context.LeaveRequests.AsNoTracking().Where(v => v.UserId == requesterId &&
                       v.Status != RequestStatus.Cancelled && v.Status != RequestStatus.Rejected)
                      .FirstOrDefaultAsync(v => _startDate <= v.ToDate && _EndDate >= v.FromDate);


                if (overlappingLeave != null)
                {
                    return ResponseDTO.Error($"You already have Leave Request #{overlappingLeave.Id} from {overlappingLeave.FromDate:dd/MM/yyyy} to {overlappingLeave.ToDate:dd/MM/yyyy}");
                }

                var user = await _context.Users.Include(u => u.Schedules).FirstOrDefaultAsync(c => c.Id == requesterId);
                if (user == null)
                    return ResponseDTO.Error("User not found.");

                // if (user.ParentId == null)
                //   return ResponseDTO.Error("You do not have a manager assigned.");
                int NetWorkingDays = await this.GetWorkDaysOnly(request.LeaveType, _startDate, _EndDate, user.ScheduleId);

                if (NetWorkingDays <= 0)
                    return ResponseDTO.Error($"Leave duration must be at least 1 working day. {NetWorkingDays}");


                var vacBalance = await _balance.GetVacationBalanceDays(user, request.LeaveType, _EndDate);
                if (vacBalance < 1)
                {
                    return ResponseDTO.Error($"You have only {vacBalance} Days Balance!!");
                }

                if (Math.Round(vacBalance , 0, MidpointRounding.AwayFromZero) < NetWorkingDays)
                    return ResponseDTO.Error($"Leave is {NetWorkingDays} days but you only have {vacBalance} days balance.");

                string filePath = string.Empty;

                if (request.DocumentURL != null && request.DocumentURL.Length > 0)
                {
                    filePath = await this.UploadDocuments(request.DocumentURL);
                    if (filePath.Contains("error", StringComparison.OrdinalIgnoreCase))
                        return ResponseDTO.Error("Cannot upload attachment.");
                }

                var NewReq = new LeaveRequestModel
                {
                    UserId = requesterId,
                    FromDate = _startDate,
                    ToDate = _EndDate,
                    LeaveTypeId = request.LeaveType,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    Comments = request.Comments,
                    Status = RequestStatus.Pending,
                    DeductedDays = NetWorkingDays,
                    Document = filePath,
                    IsCanceled = false,
                    IsCanceledIntegrated = false,
                    IsIntegrated = false,
                    CreatedBy = createdBy,
                    UpdatedBy = createdBy
                };

                await _context.AddAsync(NewReq);
                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync(WorkFlowTypeName.LeaveRequests, NewReq.Id, requesterId, null);

                List<string> UsersList = new List<string>();
                UsersList.Add(requesterId.ToString());
                UsersList.Add(user.ParentId.ToString());

                await _notification.SendPushNotification(requesterId, "Leave request is submitted by", NotiTypeEnum.Leave);
                await _notification.SendPushNotification(requesterId, "Leave request is submitted by", NotiTypeEnum.Leave); // remember to update 
                return ResponseDTO.Succeeded("Leave request submitted", NewReq);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }
        public async Task<ResponseDTO> UpdateLeaveWorkingDays(DateTime? _startDate)
        {
            try
            {
                _startDate = _startDate == null ? new DateTime(2026, 1, 1) : _startDate;

                var _leaves = await _context.LeaveRequests.Include(t => t.User).ThenInclude(s => s.Schedules).Where(v => v.FromDate >= _startDate && v.NewDeductedDays == null).ToListAsync();

                foreach (var leave in _leaves)
                {
                    int NetWorkingDays = await this.GetWorkDaysOnly(leave.LeaveTypeId, leave.FromDate, leave.ToDate, leave.User.ScheduleId);
                    leave.NewDeductedDays = NetWorkingDays;
                    _context.Update(leave);
                }

                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded("Leave request submitted");
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }

        }


        private async Task<int> GetWorkDaysOnly(int LeaveTypeID, DateTime FromDate, DateTime ToDate, int? scheduleId = null)
        {
            int _deduct = 0;
            int holidyDays = 0;
            int totalDays = (ToDate - FromDate).Days + 1;  //ToDate.Subtract(FromDate).Days + 1;

            try
            {
                var LeaveType = await _context.LeaveTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == LeaveTypeID);

                if (LeaveType == null || !LeaveType.WorkingDaysOnly)
                    return totalDays;

                int offDays = 0;
                int holidayDays = 0;

                if (scheduleId.HasValue)
                {
                    var schedule = await _context.Schedules.Include(s => s.ScheduleLines).FirstOrDefaultAsync(s => s.Id == scheduleId.Value);

                    if (schedule != null)
                    {
                        for (var date = FromDate; date <= ToDate; date = date.AddDays(1))
                        {
                            var day = schedule.ScheduleLines.FirstOrDefault(l => l.DayOfWeekID == date.DayOfWeek);

                            if (day != null && (day.IsOffDay || day.IsVirtualOffDay))
                                offDays++;
                        }
                    }
                }

                holidayDays = await _context.Holidays.Where(h => h.Date >= FromDate && h.Date <= ToDate).CountAsync();
                return totalDays - offDays - holidayDays;
            }
            catch (Exception ex)
            {
                return 0;
            }
        }
        public async Task<ResponseDTO> CreateLeaveAdjustment(int userId, LeaveTrackerDto _dto)
        {
            try
            {
                LeaveTracker _newLeave = new LeaveTracker();
                _newLeave.UpdatedAt = DateTime.Now;
                _newLeave.UpdatedAt = DateTime.Now;
                _newLeave.TransDate = _dto.TransDate;
                _newLeave.Days = _dto.Days;
                _newLeave.IsOpeningBalance = _dto.IsOpeningBalance;
                _newLeave.LeaveTypeId = _dto.LeaveTypeId;
                _newLeave.UserId = _dto.UserId;
                _newLeave.CreatedBy = userId;
                _newLeave.UpdatedBy = userId;
                await _context.AddAsync(_newLeave);
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded("Created", _newLeave);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }
        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {

            var isHRRole = httpContext.HttpContext.User.IsInRole("hr");
            var executionStrategy = _context.Database.CreateExecutionStrategy();

            return await executionStrategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    var request = await _context.LeaveRequests.FindAsync(requestId);
                    if (request == null)
                        return ResponseDTO.Error("Leave request not found");
                    var _todayDate = DateTime.UtcNow;

                    if (!isHRRole && (request.FromDate <= _todayDate || request.Status == RequestStatus.Approved))
                        return ResponseDTO.Error("Can not Delete this Leave request Please contact HR!!!");

                    // Update leave request
                    request.Status = RequestStatus.Cancelled;
                    request.UpdatedAt = DateTime.Now;

                    // Find and remove workflow instances
                    var workflowInstances = await _context.WorkflowInstances!
                        //.Include(c => c.Steps)
                        .FirstOrDefaultAsync(x => x.TargetEntityId == requestId &&
                                                 x.TargetEntity == WorkFlowTypeName.LeaveRequests);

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
                    return ResponseDTO.Error($"Error cancelling leave request: {ex.Message} - {ex.InnerException?.Message}");
                }
            });
        }

        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.LeaveRequests!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> GetActiveRequests(int userId)
        {
            var requestsData = await _context.LeaveRequests!
                   .Where(x => (x.UserId == userId))
                   .Include(x => x.LeaveType)
                   .Include(u => u.User)
                   .OrderByDescending(o => o.FromDate).Select(r => new LeaveRequestDto
                   {
                       Id = r.Id,
                       WorkerCodeID = r.User != null ? r.User.UniqueId : "",
                       WorkerName = r.User != null ? r.User.FirstName : "",
                       FromDate = r.FromDate.ToString("dd/MM/yyyy"),
                       ToDate = r.ToDate.ToString("dd/MM/yyyy"),
                       LeaveType = r.LeaveType.Name,
                       Comments = r.Comments,
                       Status = r.Status.ToString(),
                       Image = r.Document,
                       CreatedOn = r.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                       ApprovedBy = r.ApprovedBy.ToString()
                   }).ToListAsync();

            LeaveRequestDto newReq = new LeaveRequestDto
            {
                Id = 100,
                WorkerCodeID = "Public",
                WorkerName = "Public",
                FromDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ToDate = DateTime.Now.ToString("dd/MM/yyyy"),
                LeaveType = "Public",
                Comments = "Public",
                Status = "Approved",
                Image = "Public",
                CreatedOn = DateTime.Now.ToString("dd/MM/yyyy"),
                ApprovedBy = "Public",
            };
            requestsData.Add(newReq);

            var _result = ResponseDTO.Succeeded("Done", requestsData);
            return _result;
        }

        public async Task<ResponseDTO> GetLeaveRequests(int userId, LeaveFilter search, DateTime? fromDate = null)
        {
            try
            {
                fromDate ??= new DateTime(2010, 1, 1);

                string searchText = search?.SearchProperty?.Trim() ?? "";

                int pageSize = search?.PageSize ?? 100;
                int pageIndex = search?.PageIndex ?? 1;

                // -------------------------------
                // Base Query
                // -------------------------------
                var baseQuery = _context.LeaveRequests?
                    .AsNoTracking()
                    .Where(x => (x.UserId == userId || userId == 0) && x.FromDate >= fromDate).AsQueryable();

                if (search.ManagerId != null && search.ManagerId != 0)
                {
                    baseQuery = baseQuery.Where(l => l.User != null && l.User.ParentId != null && l.User.ParentId == search.ManagerId).AsQueryable();
                }
                // -------------------------------
                // Search Filter
                // -------------------------------
                if (!string.IsNullOrEmpty(searchText))
                {
                    baseQuery = baseQuery.Where(x =>
                        (x.User != null &&
                            (
                                (x.User.UniqueId != null && x.User.UniqueId.Contains(searchText)) ||
                                (x.User.FirstName != null && x.User.FirstName.Contains(searchText)) ||
                                (x.User.LastName != null && x.User.LastName.Contains(searchText))
                            )
                        )
                        ||
                        (x.LeaveType != null &&
                            x.LeaveType.Name != null &&
                            x.LeaveType.Name.Contains(searchText))
                    ).AsQueryable();
                }

                // -------------------------------
                // Leave Type Filter
                // -------------------------------
                if (search?.LeaveTypeId > 0)
                {
                    baseQuery = baseQuery.Where(x => x.LeaveTypeId == search.LeaveTypeId);
                }

                // -------------------------------
                // Total Count (before paging)
                // -------------------------------
                int totalRecords = await baseQuery.CountAsync();

                // -------------------------------
                // Main Data (DTO projection)
                // -------------------------------
                var leaveRequests = await baseQuery
                    .OrderByDescending(x => x.FromDate)
                    .Skip((pageIndex - 1) * pageSize)
                    .Take(pageSize)
                    .Select(x => new LeaveRequestDto
                    {
                        Id = x.Id,
                        WorkerCodeID = x.User != null ? x.User.UniqueId : "",
                        WorkerName = x.User != null ? x.User.FirstName : "",
                        FromDate = x.FromDate.ToString("yyyy-MM-dd"),
                        ToDate = x.ToDate.ToString("yyyy-MM-dd"),
                        LeaveType = x.LeaveType != null ? x.LeaveType.Name : "",
                        DeductedDays = x.DeductedDays,
                        TotalAcualDays = x.TotalAcualDays,
                        Comments = x.Comments ?? "",
                        Status = x.Status.ToString(),
                        Image = x.Document ?? "",
                        CreatedOn = x.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                        ApprovedBy = x.ApprovedBy.ToString(),
                        ApprovedOn = x.ApprovedOn.HasValue
                                        ? x.ApprovedOn.Value.ToString("yyyy-MM-dd")
                                        : "-"
                    })
                    .ToListAsync();

                // -------------------------------
                // Load Workflows in ONE query
                // -------------------------------
                var leaveIds = leaveRequests.Select(x => x.Id).ToList();

                var workflows = await _context.WorkflowInstances
                    .AsNoTracking()
                    .Include(w => w.Steps)
                    .Where(w => w.TargetEntity == WorkFlowTypeName.LeaveRequests && leaveIds.Contains(w.TargetEntityId))
                    .ToListAsync();

                // -------------------------------
                // Attach Steps to DTOs
                // -------------------------------
                foreach (var leave in leaveRequests)
                {
                    var workflow = workflows
                        .FirstOrDefault(w => w.TargetEntityId == leave.Id);

                    leave.Steps = workflow?.Steps?
                        .Select(s => new StepsDto
                        {
                            Id = s.Id,
                            AssignedToUserId = s.AssignedToUserId,
                            AssignedToUserName =
                                s.AssignedToUserId == null
                                    ? (s.AssignedRole?.ToLower() ?? "HR")
                                    : (_authentication.GetUserNameById(s.AssignedToUserId.Value) ?? "HR"),
                            RequesterUserId = s.RequesterUserId,
                            RequesterUserName = _authentication.GetUserNameById(s.RequesterUserId),
                            Comment = s.Comment,
                            ActionDate = s.ActionDate,
                            Status = s.Status
                        }).ToList() ?? null;
                }

                // -------------------------------
                // Response
                // -------------------------------
                return ResponseDTO.SuccessPaginatedRes(data: leaveRequests, totalRecords, pageIndex, pageSize);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message);
            }
        }


        public async Task<ResponseDTO> GetLeaveRequestsOld(int userId, LeaveFilter _serch, DateTime? _fromDate = null)
        {
            string payLoad = "";
            try
            {

                if (_fromDate == null)
                {
                    _fromDate = new DateTime(2010, 1, 1);
                }

                string _serchTxt = _serch?.SearchProperty ?? "";

                var requestsData = _context.LeaveRequests!
                    .Where(x => (x.UserId == userId || userId == 0) && x.FromDate >= _fromDate)
                    .Include(x => x.LeaveType)
                    .Include(u => u.User)
                    .OrderByDescending(o => o.FromDate).AsQueryable();

                if (!string.IsNullOrEmpty(_serchTxt))
                    requestsData = requestsData.Where(e => e.User != null && (
                       e.User.UniqueId != null && e.User.UniqueId.Contains(_serchTxt)
                    || e.User.FirstName != null && e.User.FirstName.Contains(_serchTxt)
                    || e.User.LastName != null && e.User.LastName.Contains(_serchTxt))
                    || (e.LeaveType != null && e.LeaveType.Name != null && e.LeaveType.Name.Contains(_serchTxt))).AsQueryable();

                if (_serch != null && _serch.LeaveTypeId != null && _serch.LeaveTypeId != 0)
                    requestsData = requestsData.Where(e => e.LeaveTypeId == _serch.LeaveTypeId).AsQueryable();

                int totalRecoreds = await requestsData.CountAsync();

                int pageSize = _serch?.PageSize ?? 100;
                int pageIndex = _serch?.PageIndex ?? 1;
                requestsData = requestsData.Skip((pageIndex - 1) * pageSize).Take(pageSize);

                var requests = await requestsData
                    .Select(x => new
                    {
                        Leave = x,
                        Workflow = _context.WorkflowInstances.Include(w => w.Steps).FirstOrDefault(w => w.TargetEntity == WorkFlowTypeName.LeaveRequests && w.TargetEntityId == x.Id)
                    }).ToListAsync();

                payLoad = JsonSerializer.Serialize(requests);

                var results = requests?.Select(r =>
                {
                    var steps = r.Workflow?.Steps?
                        .Select(s => new StepsDto
                        {
                            Id = s.Id,
                            AssignedToUserId = s.AssignedToUserId,
                            AssignedToUserName = s.AssignedToUserId == null ? (s.AssignedRole?.ToLower() ?? "HR") : (_authentication.GetUserNameById(s.AssignedToUserId.Value) ?? "HR"),
                            RequesterUserId = s.RequesterUserId,
                            RequesterUserName = _authentication.GetUserNameById(s.RequesterUserId),
                            Comment = s.Comment,
                            ActionDate = s.ActionDate,
                            Status = s.Status
                        }).ToList();

                    return new LeaveRequestDto
                    {
                        Id = r.Leave.Id,
                        WorkerCodeID = r.Leave.User != null ? r.Leave.User.UniqueId : "",
                        WorkerName = r.Leave.User != null ? r.Leave.User.FirstName : "",
                        FromDate = r.Leave.FromDate.ToString("dd/MM/yyyy"),
                        ToDate = r.Leave.ToDate.ToString("dd/MM/yyyy"),
                        LeaveType = r.Leave.LeaveType.Name,
                        Comments = r.Leave?.Comments ?? "",
                        Status = r.Leave?.Status.ToString() ?? "",
                        Image = r.Leave?.Document ?? "",
                        CreatedOn = r.Leave?.CreatedAt.ToString("dd/MM/yyyy HH:mm") ?? "",
                        ApprovedBy = r.Leave?.ApprovedBy.ToString() ?? "",
                        ApprovedOn = r.Leave?.ApprovedOn?.ToString("dd/MM/yyyy") ?? "-",
                        // Additional fields
                        Steps = steps?.ToList()
                    };
                }).ToList();

                //return ResponseDTO.Succeeded("Done", results);
                var _result = ResponseDTO.SuccessPaginatedRes(data: results, totalRecoreds, _serch.PageIndex, _serch.PageSize);
                return _result;
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace + " " + payLoad);
            }
        }


        public async Task<ResponseDTO> GetLeaveRequestById(int RequestID)
        {
            try
            {

                var requests = await _context.LeaveRequests
                                     .Where(x => x.Id == RequestID)
                                     .Include(x => x.LeaveType)
                                     .Select(x => new
                                     {
                                         Leave = x,
                                         Workflow = _context.WorkflowInstances
                                                .Where(w => w.TargetEntity == "LeaveRequests" && w.TargetEntityId == x.Id)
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
                var results = new LeaveRequestDto
                {
                    Id = requests.Leave.Id,
                    WorkerCodeID = requests.Leave.User != null ? requests.Leave.User.UniqueId : "",
                    WorkerName = requests.Leave.User != null ? requests.Leave.User.EmplyeeName : "",
                    FromDate = requests.Leave.FromDate.ToString("dd/MM/yyyy"),
                    ToDate = requests.Leave.ToDate.ToString("dd/MM/yyyy"),
                    LeaveType = requests.Leave.LeaveType.Name,
                    Comments = requests.Leave.Comments,
                    Status = requests.Leave.Status.ToString(),
                    Image = requests.Leave.Document,
                    CreatedOn = requests.Leave.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                    ApprovedBy = requests.Leave.ApprovedBy.ToString(),
                    ApprovedOn = requests.Leave.ApprovedOn?.ToString("dd/MM/yyyy") ?? "-",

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

        public async Task<ResponseDTO> GetLeaveTypes()
        {
            var _recs = await _context.LeaveTypes
                .Select(x => new LeaveTypeDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    IsImgRequired = x.IsImgRequired
                })
                .ToListAsync();

            return ResponseDTO.Succeeded("Done", _recs);
        }

        public async Task<ResponseDTO> UpdateDocument(int requestId, string documentUrl)
        {
            var request = await _context.LeaveRequests.FindAsync(requestId);
            if (request != null)
            {
                request.Document = documentUrl;
                request.UpdatedAt = DateTime.Now;
                _context.Update(request);
                await _context.SaveChangesAsync();
            }
            return ResponseDTO.Succeeded(_data: request);
        }

        public async Task<ResponseDTO> CancelLeaveDays(int requestId)
        {
            var request = await _context.LeaveRequests.FindAsync(requestId);
            if (request != null && request.Status == RequestStatus.Approved && request.IsCanceled == false)
            {
                request.IsCanceled = true;
                request.Status = RequestStatus.Cancelled;
                request.UpdatedAt = DateTime.Now;
                _context.Update(request);
                await _context.SaveChangesAsync();
            }
            return ResponseDTO.Succeeded(_data: request);
        }
        public async Task<string> UploadDocuments(IFormFile file)
        {
            if (file == null)
                return "error No file";

            var userId = httpContext.HttpContext.GetUserId();
            try
            {
                string FolderName = "Upload/LeaveRequestDocuments";
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", FolderName);

                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                string extension = Path.GetExtension(file.FileName);
                var UniqueFileName = $@"{userId}_{DateTime.Now.Ticks}" + extension;
                var filePath = $"{uploadsFolder}/{UniqueFileName}";

                // Full path to file in temp location
                if (file.Length > 0)
                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);

                return $"{FolderName}/{UniqueFileName}";
            }
            catch (Exception ex)
            {
                return $"error Something went wrong {ex.Message} - {ex.StackTrace}!";
            }
        }

        public async Task<ResponseDTO> GetActiveLeaveERP()
        {
            try
            {
                var requestsData = _context.LeaveRequests!
                    .Where(x => x.Status == RequestStatus.Approved && x.IsIntegrated == false)
                    .Include(x => x.LeaveType)
                    .Include(u => u.User)
                    .OrderByDescending(o => o.FromDate).AsQueryable();

                var Final = await requestsData.Select(r => new VacationModelDTO
                {
                    RequestID = r.Id,
                    FromDate = r.FromDate,
                    Notes = r.Comments,
                    RequestDate = r.CreatedAt,
                    ToDate = r.ToDate,
                    VacationTypeId = r.LeaveType.ERPCode,
                    WorkerCodeId = r.User.UniqueId

                }).ToListAsync();
                // was returning the entities (with the whole AppUser) instead of the DTO list
                return ResponseDTO.Succeeded("Done", Final);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

    }
}

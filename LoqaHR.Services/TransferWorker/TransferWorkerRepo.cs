using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Core.Services.Notification;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.WorkerBank;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Travel;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Workflow;

namespace LoqaHR.Services.TransferWorker
{
    public class TransferWorkerRepo : ITransferWorker
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;

        private readonly IWorkflowEngineService _workflowEngine;
        private readonly IAuthentication _authentication;
        public TransferWorkerRepo(AppDbContext context,
            INotification notification,
            IWorkflowEngineService workflowEngine,
            IAuthentication authentication)
        {
            _context = context;
            _notification = notification;
            _authentication = authentication;
            _workflowEngine = workflowEngine;
        }

        public async Task<ResponseDTO> GetRequests(int userId)
        {
            //var users = await _context.Users
            //    .Select(x => new AppUser { Id = x.Id, FirstName = x.FirstName, LastName = x.LastName })
            //    .ToListAsync();
            try
            {
                var requests = await _context.TransferWorker!
                .Where(x => x.UserId == userId || userId == 0)
                .Include(t => t.ToBranch)
                .Include(f => f.FromBranch)
                .Include(t => t.BusinessUnitFrom)
                .Include(f => f.BusinessUnitTo)
                .Include(t => t.departmentFrom)
                .Include(f => f.departmentTo)
                .Include(u => u.User)
                .OrderByDescending(o => o.CreatedAt)
                .Select(x => new TransferWorkerDto
                {
                    Id = x.Id,
                    WorkerCodeID = x.User != null ? x.User.UniqueId : "",
                    WorkerName = x.User != null ? x.User.FirstName : "",
                    BranchID = x.FromBranch.Name.ToString(),
                    ToBranchID = x.ToBranch.Name,
                    BusinessUnitID = x.BusinessUnitFrom.Name.ToString(),
                    ToBusinessUnitID = x.BusinessUnitTo.Name.ToString(),
                    DepartmentID = x.departmentFrom.Name.ToString(),
                    ToDepartmentID = x.departmentTo.Name.ToString(),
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

        public async Task<ResponseDTO> GetRequestById(int id, int UserId = 0)
        {
            try
            {

                var requests = await _context.TransferWorker!
                    .Where(x => x.Id == id)
                    .Include(t => t.ToBranch)
                .Include(f => f.FromBranch)
                .Include(t => t.BusinessUnitFrom)
                .Include(f => f.BusinessUnitTo)
                .Include(t => t.departmentFrom)
                .Include(f => f.departmentTo)
                    .Include(u => u.User)
                    .Select(x => new
                    {
                        NewReq = x,
                        Workflow = _context.WorkflowInstances.Include(w => w.Steps).FirstOrDefault(w => w.TargetEntity == WorkFlowTypeName.TransferRequest && w.TargetEntityId == x.Id)
                    }).FirstOrDefaultAsync();

                if (requests == null)
                    return ResponseDTO.Error("Can not found this Record!!!");
                /* if (UserId != 0)
                 {
                     if (requests.NewReq.UserId != UserId)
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
                var results = new FirstTransferWorkerDto
                {
                    Id = requests.NewReq.Id,
                    WorkerCodeID = requests.NewReq.User != null ? requests.NewReq.User.UniqueId : "",
                    WorkerName = requests.NewReq.User != null ? requests.NewReq.User.FirstName : "",
                    BranchID = requests.NewReq?.FromBranch != null ? requests.NewReq?.FromBranch?.Name.ToString() : "-",
                    ToBranchID = requests.NewReq.ToBranch != null ? requests.NewReq.ToBranch?.Name : "",
                    BusinessUnitID = requests.NewReq.BusinessUnitFrom != null ? requests.NewReq.BusinessUnitFrom?.Name.ToString() : "",
                    ToBusinessUnitID = requests.NewReq.BusinessUnitTo != null ? requests.NewReq.BusinessUnitTo?.Name.ToString() : "",
                    DepartmentID = requests.NewReq.departmentFrom != null ? requests.NewReq.departmentFrom?.Name.ToString() : "",
                    ToDepartmentID = requests.NewReq.departmentTo != null ? requests.NewReq.departmentTo?.Name.ToString() : "",
                    IsApproved = requests.NewReq.IsApproved,
                    CreatedOn = requests.NewReq.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    ApprovedBy = requests.NewReq.ApprovedBy.ToString(),

                    ApprovedOn = requests.NewReq.ApprovedOn != null ? requests.NewReq.ApprovedOn.Value.ToString("yyyy-MM-dd") : "-",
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

        public async Task<TransferWorkerModel?> GetLastRequest(int userId)
        {
            return await _context.TransferWorker!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .FirstOrDefaultAsync();
        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.TransferWorker!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }
        public async Task<ResponseDTO> GetLastRequestByUser(int userId)
        {
            try
            {
                var _oldRequest = await GetLastRequest(userId);
                string UserCostCenters = $"Current BusinessUnit {_oldRequest?.BusinessUnitTo?.Name} - Branch {_oldRequest?.ToBranch?.Name} - Department {_oldRequest?.departmentTo?.Name}";
                return ResponseDTO.Succeeded(_data: UserCostCenters);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }

        public async Task<ResponseDTO> CreateRequest(int userId, CreateTransferWorkerRequest request)
        {
            try
            {
                int WorkerId = request.WorkerId != null ? (int)request.WorkerId : userId;
                var _oldRequest = await GetLastRequest(WorkerId);
                var _NewRequest = new TransferWorkerModel
                {
                    UserId = WorkerId,
                    BranchID = _oldRequest?.BranchID,
                    BusinessUnitID = _oldRequest?.BusinessUnitID,
                    DepartmentID = _oldRequest?.DepartmentID,
                    ToBranchID = request.ToBranchID,
                    ToBusinessUnitID = request.ToBusinessUnitID,
                    ToDepartmentID = request.ToDepartmentID,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    WorkflowState = RequestStatus.Pending,
                    IsApproved = false,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                };
                await _context.AddAsync(_NewRequest);
                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync(WorkFlowTypeName.TransferRequest, _NewRequest.Id, userId, null);

                await _notification.SendPushNotification(userId, "New Transfer Request", NotiTypeEnum.Transfer);

                return ResponseDTO.Succeeded(_data: _NewRequest);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"{ex.Message} {ex.StackTrace}");
            }
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateTransferWorkerRequest reqModel)
        {
            var request = await _context.TransferWorker.FindAsync(reqModel.Id);
            if (request == null)
            {
                return ResponseDTO.Error("Can not Found the Request");
            }
            request.BusinessUnitID = request.BusinessUnitID;
            request.BranchID = request.BranchID;
            request.DepartmentID = request.DepartmentID;

            request.ToBusinessUnitID = reqModel.ToBusinessUnitID;
            request.ToBranchID = reqModel.ToBranchID;
            request.ToDepartmentID = reqModel.ToDepartmentID;

            request.IsApproved = false;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded(_data: request);
        }
        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.TransferWorker!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            if (request.WorkflowState == RequestStatus.Pending)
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

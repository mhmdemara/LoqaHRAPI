using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.WorkFlow;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Workflow;

/// <summary>
/// Approval inbox (reworked).
///  - Pending list = steps assigned to me, to my roles, or to someone who delegated to me (active delegation).
///  - Removed the hard-coded "userId == 443" exception: create delegations for that case instead.
///  - The requester never sees his own request in his approval inbox.
///  - History (approved/rejected) = steps I acted on (also as delegate) or assigned to me.
///  - User names loaded in one query (no N+1), null-safe request details.
/// </summary>
public class ApprovalService : IApprovalService
{
	private readonly AppDbContext _db;
	private readonly IWorkflowEngineService _workflowEngine;
	private readonly IHttpContextAccessor _context;
	private readonly IEnumerable<IWorkflowRequestDetailsProvider> _detailsProviders;

	public ApprovalService(AppDbContext db, IWorkflowEngineService workflowEngine, IHttpContextAccessor context, IEnumerable<IWorkflowRequestDetailsProvider>? detailsProviders = null)
	{
		_db = db;
		_workflowEngine = workflowEngine;
		_context = context;
        _detailsProviders = detailsProviders ?? Array.Empty<IWorkflowRequestDetailsProvider>();
	}

	/// <summary>The steps an approvals list shows: scope (mine / all / inactive approvers) + search + type, requester and approver filters.</summary>
	private IQueryable<WorkflowStepInstance> ScopeQuery(WorkflowState _WorkflowState, ApprovalFilter _serch, int userId, bool isAdmin, bool OldEmployee, List<string> myRoles, DateTime today)
	{
		IQueryable<WorkflowStepInstance> q = _db.WorkflowStepInstances.Where(s => s.Status == _WorkflowState);
		//var isAdmin = (_context?.HttpContext?.User?.IsInRole("admin") ?? false) || (_context?.HttpContext?.User?.IsInRole("hr") ?? false);

        if (!isAdmin)
		{
			if (_WorkflowState == WorkflowState.PendingApproval)
			{
				q = q.Where(s => s.RequesterUserId != userId && (
					s.AssignedToUserId == userId
					|| (s.AssignedRole != null && myRoles.Contains(s.AssignedRole))
					|| _db.WorkflowDelegations.Any(d =>
						d.IsActive && d.DelegateUserId == userId && d.FromDate <= today && d.ToDate >= today
						&& (d.TargetEntity == null || d.TargetEntity == "" || d.TargetEntity == s.WorkflowInstance.TargetEntity)
						&& (d.DelegatorUserId == s.AssignedToUserId
							|| (d.IncludeRoleTasks && s.AssignedRole != null
								&& _db.UserRoles.Any(ur => ur.UserId == d.DelegatorUserId
									&& _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == s.AssignedRole)))))));
			}
			else
			{
				q = q.Where(s => s.ActionByUserId == userId || s.AssignedToUserId == userId || s.OnBehalfOfUserId == userId);
			}
		}
		if(OldEmployee)
            q = q.Where(s => s.AssignedUser != null && s.AssignedUser.Status != UserStatus.Active);
        
		string text = _serch.SearchProperty ?? "";
		if (!string.IsNullOrWhiteSpace(text))
		{
			q = q.Where(e =>
				(e.RequesterUser != null && ((e.RequesterUser.UniqueId != null && e.RequesterUser.UniqueId.Contains(text))
				                             || e.RequesterUser.FirstName.Contains(text)
				                             || (e.RequesterUser.LastName != null && e.RequesterUser.LastName.Contains(text))))
				|| (e.WorkflowInstance != null && e.WorkflowInstance.TargetEntity.Contains(text)));
		}

		if (!string.IsNullOrWhiteSpace(_serch.TargetEntity))
			q = q.Where(s => s.WorkflowInstance.TargetEntity == _serch.TargetEntity);
		if (_serch.RequesterUserId is int requester && requester > 0)
			q = q.Where(s => s.RequesterUserId == requester);
		if (_serch.AssignedToUserId is int approver && approver > 0)
			q = q.Where(s => s.AssignedToUserId == approver);
		return q;
	}

	public async Task<ResponseDTO> FilterOptions(WorkflowState state, int userId, bool isAdmin = false, bool oldEmployee = false)
	{
		var myRoles = await WorkflowAccess.GetUserRolesAsync(_db, userId);
		var q = ScopeQuery(state, new ApprovalFilter(), userId, isAdmin, oldEmployee, myRoles, DateTime.Today);
		var rows = await q.Select(s => new { s.WorkflowInstance.TargetEntity, s.RequesterUserId, s.AssignedToUserId }).ToListAsync();
		var ids = rows.Select(r => r.RequesterUserId).Concat(rows.Where(r => r.AssignedToUserId.HasValue).Select(r => r.AssignedToUserId!.Value)).Distinct().ToList();
		var people = await _db.Users.IgnoreQueryFilters().Where(u => ids.Contains(u.Id))
			.Select(u => new { u.Id, Name = (u.FirstName + " " + (u.LastName ?? "")).Trim(), u.UniqueId }).ToDictionaryAsync(u => u.Id);
		ApprovalFilterPersonDto P(int id, int count) => new()
		{
			Id = id, Name = people.TryGetValue(id, out var p) ? p.Name : id.ToString(), Code = people.TryGetValue(id, out var c) ? c.UniqueId : null, Count = count,
		};
		return ResponseDTO.Succeeded("Done", new ApprovalFilterOptionsDto
		{
			TargetEntities = rows.Select(r => r.TargetEntity).Distinct().OrderBy(x => x).ToList(),
			Requesters = rows.GroupBy(r => r.RequesterUserId).Select(g => P(g.Key, g.Count())).OrderBy(p => p.Name).ToList(),
			Approvers = rows.Where(r => r.AssignedToUserId.HasValue).GroupBy(r => r.AssignedToUserId!.Value).Select(g => P(g.Key, g.Count())).OrderBy(p => p.Name).ToList(),
		});
	}

	public async Task<ResponseDTO> PendingForApprove(WorkflowState _WorkflowState, ApprovalFilter _serch, int userId, bool isAdmin = false, bool OldEmployee = false)
	{
		_serch ??= new ApprovalFilter();
		int pageSize = _serch.PageSize <= 0 ? 25 : _serch.PageSize;
		int pageIndex = _serch.PageIndex <= 0 ? 1 : _serch.PageIndex;
		var today = DateTime.Today;
		var myRoles = await WorkflowAccess.GetUserRolesAsync(_db, userId);

		var q = ScopeQuery(_WorkflowState, _serch, userId, isAdmin, OldEmployee, myRoles, today);

		int total = await q.CountAsync();

		var rows = await q
			.OrderByDescending(s => s.ActionDate)
			.Skip((pageIndex - 1) * pageSize)
			.Take(pageSize)
			.Select(s => new
			{
				s.Id,
				StepOrder = s.Step.StepOrder,
				s.AssignedToUserId,
				s.AssignedRole,
				s.RequesterUserId,
				s.Status,
				s.Comment,
				s.ActionDate,
				s.WorkflowInstanceId,
				s.StepId,
				s.ActionByUserId,
				s.OnBehalfOfUserId,
				s.DueAt,
				s.EscalationCount,
				s.EscalatedFromUserId,
				Instance = new WorkflowInstanceDto
				{
					Id = s.WorkflowInstance.Id,
					Status = s.WorkflowInstance.Status,
					TargetEntity = s.WorkflowInstance.TargetEntity,
					TargetEntityId = s.WorkflowInstance.TargetEntityId
				}
			})
			.ToListAsync();

		// ---- names in one query
		var names = await NamesAsync(rows
			.SelectMany(r => new[] { r.AssignedToUserId, (int?)r.RequesterUserId, r.ActionByUserId, r.OnBehalfOfUserId, r.EscalatedFromUserId })
			.Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList());

		var list = new List<WorkflowStepInstanceDto>();
		foreach (var r in rows)
		{
			bool viaRole = r.AssignedToUserId == null && r.AssignedRole != null && myRoles.Contains(r.AssignedRole, StringComparer.OrdinalIgnoreCase);
			bool delegated = _WorkflowState == WorkflowState.PendingApproval && !isAdmin && r.AssignedToUserId != userId && !viaRole;
			string assignedName = r.AssignedToUserId.HasValue ? Name(names, r.AssignedToUserId.Value) : (r.AssignedRole ?? "");

			list.Add(new WorkflowStepInstanceDto
			{
				Id = r.Id,
				StepOrder = r.StepOrder,
				AssignedToUserId = r.AssignedToUserId,
				RequesterUserId = r.RequesterUserId,
				AssignedToUserName = assignedName,
				RequesterUserName = Name(names, r.RequesterUserId),
				Status = r.Status,
				Comment = r.Comment,
				ActionDate = r.ActionDate,
				WorkflowInstanceId = r.WorkflowInstanceId,
				StepId = r.StepId,
				WorkflowInstance = r.Instance,
				ActionByUserName = r.ActionByUserId.HasValue ? Name(names, r.ActionByUserId.Value) : null,
				OnBehalfOfUserName = r.OnBehalfOfUserId.HasValue ? Name(names, r.OnBehalfOfUserId.Value) : null,
				IsDelegated = delegated,
				DelegatedFromUserName = delegated ? assignedName : null,
				// only the approver named on a waiting step may forward it (not a role step, not a delegate)
				CanForward = r.Status == WorkflowState.PendingApproval && r.AssignedToUserId == userId && string.IsNullOrEmpty(r.AssignedRole),
				DueAt = r.DueAt,
				IsOverdue = r.Status == WorkflowState.PendingApproval && r.DueAt.HasValue && r.DueAt < DateTime.UtcNow,
				EscalationCount = r.EscalationCount,
				EscalatedFromUserName = r.EscalatedFromUserId.HasValue ? Name(names, r.EscalatedFromUserId.Value) : null,
				requestDetails = await GetRequestDataAsync(r.Instance.TargetEntity, r.Instance.TargetEntityId, r.WorkflowInstanceId)
			});
		}

		return ResponseDTO.SuccessPaginatedRes(list, total, pageIndex, pageSize);
	}

	public async Task<ResponseDTO> ApproveStepAsync(ApproveRejectDto model, int CurrentuserId)
	{
		try
		{
			return await _workflowEngine.MoveToNextStepAsync(model, CurrentuserId);
		}
		catch (Exception ex)
		{
			return ResponseDTO.Error(ex.Message);
		}
	}

	public async Task<ResponseDTO> RejectStepAsync(ApproveRejectDto model, int userId)
	{
		return await _workflowEngine.RejectWorkflow(model, userId);
	}

	public async Task<ResponseDTO> RequestStepsAsync(string targetEntity, int entityId, int userId)
	{
		var instance = await _db.WorkflowInstances.AsNoTracking()
			.Where(w => w.TargetEntity == targetEntity && w.TargetEntityId == entityId)
			.OrderByDescending(w => w.Id).FirstOrDefaultAsync();
		if (instance == null)
			return ResponseDTO.Succeeded("Done", new RequestStepsDto { TargetEntity = targetEntity, EntityId = entityId, Status = "None" });

		var roles = await WorkflowAccess.GetUserRolesAsync(_db, userId);
		var isHr = roles.Any(r => WorkflowAccess.OverrideRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
		if (!isHr)
		{
			var involved = await _db.WorkflowStepInstances.AnyAsync(s => s.WorkflowInstanceId == instance.Id &&
				(s.RequesterUserId == userId || s.AssignedToUserId == userId || s.ActionByUserId == userId || s.OnBehalfOfUserId == userId
				 || (s.AssignedRole != null && roles.Contains(s.AssignedRole))));
			if (!involved) return ResponseDTO.Error("You can not see this request");
		}

		var steps = await WorkflowStepsReader.ForInstanceAsync(_db, instance.Id);
		foreach (var e in await _workflowEngine.ExpectedStepsAsync(instance.Id)) steps.Add(e);
		return ResponseDTO.Succeeded("Done", new RequestStepsDto
		{
			TargetEntity = targetEntity, EntityId = entityId, Status = instance.Status.ToString(), Steps = steps,
		});
	}

	public Task<ResponseDTO> ReassignStepsAsync(ReassignStepsDto model, int userId) =>
		_workflowEngine.ReassignStepsAsync(model.StepInstanceIds, model.NewAssigneeUserId, model.Reason, userId);

	public Task<ResponseDTO> ForwardStepAsync(ReassignStepDto model, int userId) =>
		_workflowEngine.ForwardStepAsync(model.StepInstanceId, model.NewAssigneeUserId, model.Reason, userId);

	// =============================================================== request details

	private async Task<RequestDataDTO> GetRequestDataAsync(string requestType, int requestId, int workflowInstanceId)
	{
		var result = new RequestDataDTO();
		var steps = await StepsAsync(workflowInstanceId);

		switch (requestType)
		{
			case "LeaveRequests":
			{
				var r = await _db.LeaveRequests.Include(i => i.User).Include(i => i.LeaveType).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.Status.ToString(), r.FromDate, "Leave Requests", "Leave for", r.User, r.Document,
						"Leave Type " + r.LeaveType?.Name, "start from " + r.FromDate.ToString("yyyy-MM-dd"), "End in " + r.ToDate.ToString("yyyy-MM-dd"));
				break;
			}
			case "ResignationRequests":
			{
				var r = await _db.ResignationRequest.Include(i => i.User).Include(i => i.ResignationType).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.Status.ToString(), r.CreatedAt, "Resignation Requests", "Resignation for", r.User, null,
						"Resignation Type " + r.ResignationType?.Name, "Last Working Date " + r.LastWorkingDate.ToString("yyyy-MM-dd"));
				break;
			}
			case "LoanRequests":
			{
				// FIX: NullReferenceException when the loan was not found
				var r = await _db.LoanRequests.Include(i => i.User).Include(i => i.LoanType).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.Status.ToString(), r.TransDate, "Loan Requests", "Loan for", r.User, null,
						"Loan Type " + r.LoanType?.Name, "Amount " + r.Amount.ToString("0.##"), "Loan Date " + r.TransDate.ToString("yyyy-MM-dd"));
				break;
			}
			case "BankInstallationRequests":
			{
				var r = await _db.BankInstallation.Include(i => i.User).Include(i => i.WorkerBank).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.WorkflowState.ToString(), r.RequestDate, "Bank Installation Requests", "Bank Installation for", r.User, null,
						"Bank Name : " + r.WorkerBank?.BankName, "Request Date: " + r.RequestDate.ToString("yyyy-MM-dd"));
				break;
			}
			case "ClearanceRequests":
			{
				var r = await _db.MZYClearance.Include(i => i.User).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.WorkflowState.ToString(), r.TransDate, "Clearance Requests", "Clearance for", r.User, null,
						"Worker Name : " + r.User?.FirstName, "Request Date: " + r.TransDate.ToString("yyyy-MM-dd"));
				break;
			}
			case "TrainingRequests":
			{
				var r = await _db.TrainingRequest.Include(i => i.User).Include(i => i.TrainingType).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.Status.ToString(), r.TransDate, "Training Requests", "Training for", r.User, null,
						"Training Type : " + r.TrainingType?.Name, "Request Date: " + r.CreatedAt.ToString("yyyy-MM-dd"));
				break;
			}
			case "PermissionRequests":
			{
				var r = await _db.PermissionRequest.Include(i => i.User).Include(i => i.PermissionType).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					// FIX: was labelled "Leave Requests"
					result = Build(r.Status.ToString(), r.TransDate, "Permission Requests", "Permission for", r.User, null,
						"Permission Type : " + r.PermissionType?.Name, "Request Date: " + r.CreatedAt.ToString("yyyy-MM-dd"));
				break;
			}
			case "TravelRequests":
			{
				var r = await _db.TravelRequest.Include(i => i.User).Include(i => i.TravelTo).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.Status.ToString(), r.TravelDate, "Travel Requests", "Travel Request for", r.User, null,
						"Travel To : " + r.TravelTo?.TravelTo,
						$"Request Date: {r.TravelDate:yyyy-MM-dd} To Date: {r.TravelToDate:yyyy-MM-dd} Days {r.TravelDays}");
				break;
			}
			case "VisaExitRequests":
			{
				var r = await _db.MZYExitVisa.Include(i => i.User).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.WorkflowState.ToString(), r.FromDate, "Reentry Requests", "Visa Exit for", r.User, null,
						"Exit Visa Type : " + r.ExitVisaType, "Request Date: " + r.CreatedAt.ToString("yyyy-MM-dd"));
				break;
			}
			case "RelativesRequests":
			{
				var r = await _db.Relatives.Include(i => i.User).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					// FIX: title was "Visa Exit for", status typo "Pennding"
					result = Build(r.ApprovedOn.HasValue ? "Approved" : "Pending", r.CreatedAt, "Relatives Requests", "Relatives for", r.User, null,
						"Relation Type : " + r.RelationType, "Request Date: " + r.CreatedAt.ToString("yyyy-MM-dd"));
				break;
			}
			case "ExpenseRequests":
			{
				var r = await _db.ExpenseRequests.Include(i => i.User).Include(x => x.ExpenseType).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.Status.ToString(), r.ForDate, "Expense Requests", "Expense for", r.User, r.ImgUrl,
						"Expense Type : " + r.ExpenseType?.Name, "Amount " + r.Amount.ToString("0.##"), "Request Date: " + r.CreatedAt.ToString("yyyy-MM-dd"));
				break;
			}
			case "TransferRequest":
			{
				var r = await _db.TransferWorker.Include(i => i.User).FirstOrDefaultAsync(c => c.Id == requestId);
				if (r != null)
					result = Build(r.WorkflowState.ToString(), r.CreatedAt, "Transfer Requests", "Transfer for", r.User, null,
						$"From department {r.DepartmentID} to {r.ToDepartmentID}", "Request Date: " + r.CreatedAt.ToString("yyyy-MM-dd"));
				break;
			}
			default:
			{
				// NEW: modules (recruitment...) describe their own requests
				var provider = _detailsProviders.FirstOrDefault(p => p.Handles(requestType));
				if (provider != null)
					result = await provider.GetDetailsAsync(requestType, requestId) ?? result;
				break;
			}
		}

		result.Steps = steps;
		return result;
	}

	private static RequestDataDTO Build(string status, DateTime? date, string type, string titlePrefix, AppUser? user, string? attachment, params string[] lines)
	{
		string name = user?.GetFullName() ?? "";
		var info = new List<string>(lines);
		info.Insert(info.Count > 0 ? 1 : 0, "Branch " + user?.Address);
		info.Insert(Math.Min(2, info.Count), "Department " + user?.DepartmentCode);
		return new RequestDataDTO
		{
			Status = status,
			TransDate = date,
			RequestType = type,
			Title = titlePrefix + " " + name,
			UserName = name,
			Attachment = attachment,
			RequestInfo = string.Join(Environment.NewLine, info)
		};
	}

	private Task<List<StepsDto?>> StepsAsync(int workflowInstanceId) => WorkflowStepsReader.ForInstanceAsync(_db, workflowInstanceId);

	private async Task<Dictionary<int, string>> NamesAsync(List<int> ids)
	{
		if (ids.Count == 0) return new Dictionary<int, string>();
		// IgnoreQueryFilters: show names of inactive users in history too
		var users = await _db.Users.IgnoreQueryFilters()
			.Where(u => ids.Contains(u.Id))
			.Select(u => new { u.Id, u.FirstName, u.LastName })
			.ToListAsync();
		return users.ToDictionary(u => u.Id, u => string.IsNullOrWhiteSpace(u.LastName) ? u.FirstName : u.LastName);
	}

	private static string Name(Dictionary<int, string> names, int id) => names.TryGetValue(id, out var n) ? n : string.Empty;
}

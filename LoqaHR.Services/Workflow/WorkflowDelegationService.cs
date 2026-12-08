using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkFlow;
using LoqaHR.Dtos.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Workflow;

public interface IWorkflowDelegationService
{
	/// <summary>Delegations I gave and received.</summary>
	Task<ResponseDTO> GetMyDelegations(int userId);

	/// <summary>HR / admin: all delegations.</summary>
	Task<ResponseDTO> GetAll(WorkflowDelegationFilterDto filter);

	/// <param name="isHr">HR / admin can create a delegation for another delegator.</param>
	Task<ResponseDTO> Create(int currentUserId, bool isHr, CreateWorkflowDelegationDto model);

	Task<ResponseDTO> Revoke(int currentUserId, bool isHr, int id);

	Task<ResponseDTO> SearchUsers(string? search);
}

public class WorkflowDelegationService : IWorkflowDelegationService
{
	private readonly AppDbContext _db;
	private readonly IPushNotification _push;

	public const int MaxDays = 365;

	public WorkflowDelegationService(AppDbContext db, IPushNotification push)
	{
		_db = db;
		_push = push;
	}

	public async Task<ResponseDTO> GetMyDelegations(int userId)
	{
		try
		{
			var rows = await Project(_db.WorkflowDelegations.Where(d => d.DelegatorUserId == userId || d.DelegateUserId == userId))
				.OrderByDescending(d => d.FromDate)
				.ToListAsync();
			rows.ForEach(Finish);

			return ResponseDTO.Succeeded("Done", new MyDelegationsDto
			{
				Given = rows.Where(r => r.DelegatorUserId == userId).ToList(),
				Received = rows.Where(r => r.DelegateUserId == userId).ToList()
			});
		}
		catch (Exception ex)
		{
			return ResponseDTO.Error(ex.Message);
		}
	}

	public async Task<ResponseDTO> GetAll(WorkflowDelegationFilterDto filter)
	{
		try
		{
			filter ??= new WorkflowDelegationFilterDto();
			var today = DateTime.Today;
			var q = _db.WorkflowDelegations.AsQueryable();

			if (filter.UserId.HasValue)
				q = q.Where(d => d.DelegatorUserId == filter.UserId || d.DelegateUserId == filter.UserId);

			switch (filter.State)
			{
				case "Active": q = q.Where(d => d.IsActive && d.FromDate <= today && d.ToDate >= today); break;
				case "Scheduled": q = q.Where(d => d.IsActive && d.FromDate > today); break;
				case "Expired": q = q.Where(d => d.IsActive && d.ToDate < today); break;
				case "Revoked": q = q.Where(d => !d.IsActive); break;
			}

			int pageSize = filter.PageSize <= 0 ? 25 : filter.PageSize;
			int pageIndex = filter.PageIndex <= 0 ? 1 : filter.PageIndex;
			int total = await q.CountAsync();
			var rows = await Project(q.OrderByDescending(d => d.FromDate).ThenByDescending(d => d.Id).Skip((pageIndex - 1) * pageSize).Take(pageSize))
				.ToListAsync();
			rows.ForEach(Finish);

			return ResponseDTO.SuccessPaginatedRes(rows, total, pageIndex, pageSize);
		}
		catch (Exception ex)
		{
			return ResponseDTO.Error(ex.Message);
		}
	}

	public async Task<ResponseDTO> Create(int currentUserId, bool isHr, CreateWorkflowDelegationDto model)
	{
		try
		{
			int delegatorId = isHr && model.DelegatorUserId is > 0 ? model.DelegatorUserId.Value : currentUserId;
			var from = model.FromDate.Date;
			var to = model.ToDate.Date;
			string? target = string.IsNullOrWhiteSpace(model.TargetEntity) ? null : model.TargetEntity.Trim();

			// ---------- validation ----------
			if (model.DelegateUserId == delegatorId)
				return ResponseDTO.Error("You can not delegate to yourself");
			if (to < from)
				return ResponseDTO.Error("End date must be on or after the start date");
			if (to < DateTime.Today)
				return ResponseDTO.Error("End date is in the past");
			if ((to - from).TotalDays > MaxDays)
				return ResponseDTO.Error($"A delegation can not be longer than {MaxDays} days");
			if (target != null && WorkflowEntityRegistry.Find(target) == null)
				return ResponseDTO.Error("Unknown request type: " + target);
			if (!await _db.Users.AnyAsync(u => u.Id == delegatorId))
				return ResponseDTO.Error("Delegator not found or inactive");
			if (!await _db.Users.AnyAsync(u => u.Id == model.DelegateUserId))
				return ResponseDTO.Error("Delegate not found or inactive");

			var overlap = await _db.WorkflowDelegations
				.Where(d => d.IsActive && d.DelegatorUserId == delegatorId && d.FromDate <= to && d.ToDate >= from
				            && (d.TargetEntity == null || d.TargetEntity == "" || target == null || d.TargetEntity == target))
				.Select(d => new { d.FromDate, d.ToDate })
				.FirstOrDefaultAsync();
			if (overlap != null)
				return ResponseDTO.Error($"There is already a delegation from {overlap.FromDate:dd/MM/yyyy} to {overlap.ToDate:dd/MM/yyyy} for the same requests. Revoke it first.");

			// ---------- save ----------
			var entity = new WorkflowDelegation
			{
				DelegatorUserId = delegatorId,
				DelegateUserId = model.DelegateUserId,
				FromDate = from,
				ToDate = to,
				TargetEntity = target,
				IncludeRoleTasks = model.IncludeRoleTasks,
				Reason = model.Reason?.Trim(),
				IsActive = true,
				CreatedAt = DateTime.Now,
				UpdatedAt = DateTime.Now,
				CreatedBy = currentUserId,
				UpdatedBy = currentUserId
			};
			await _db.WorkflowDelegations.AddAsync(entity);
			await _db.SaveChangesAsync();

			string delegatorName = await NameOf(delegatorId);
			string scope = target == null ? "all requests" : WorkflowEntityRegistry.DisplayName(target) + "s";
			await SafePush(model.DelegateUserId, $"{delegatorName} delegated approvals of {scope} to you from {from:dd/MM/yyyy} to {to:dd/MM/yyyy}.");
			if (delegatorId != currentUserId)
				await SafePush(delegatorId, $"HR delegated your approvals of {scope} to {await NameOf(model.DelegateUserId)} from {from:dd/MM/yyyy} to {to:dd/MM/yyyy}.");

			return ResponseDTO.Succeeded("Delegation created", entity.Id);
		}
		catch (Exception ex)
		{
			return ResponseDTO.Error(ex.Message);
		}
	}

	public async Task<ResponseDTO> Revoke(int currentUserId, bool isHr, int id)
	{
		try
		{
			var d = await _db.WorkflowDelegations.FirstOrDefaultAsync(x => x.Id == id);
			if (d == null) return ResponseDTO.Error("Delegation not found");
			if (!isHr && d.DelegatorUserId != currentUserId && d.DelegateUserId != currentUserId)
				return ResponseDTO.Error("You can not revoke this delegation");
			if (!d.IsActive) return ResponseDTO.Error("Delegation already revoked");

			d.IsActive = false;
			d.RevokedAt = DateTime.Now;
			d.RevokedBy = currentUserId;
			d.UpdatedAt = DateTime.Now;
			d.UpdatedBy = currentUserId;
			await _db.SaveChangesAsync();

			int other = currentUserId == d.DelegateUserId ? d.DelegatorUserId : d.DelegateUserId;
			await SafePush(other, $"The approval delegation from {d.FromDate:dd/MM/yyyy} to {d.ToDate:dd/MM/yyyy} was revoked.");
			return ResponseDTO.Succeeded("Delegation revoked");
		}
		catch (Exception ex)
		{
			return ResponseDTO.Error(ex.Message);
		}
	}

	public async Task<ResponseDTO> SearchUsers(string? search)
	{
		var q = _db.Users.AsQueryable();
		if (!string.IsNullOrWhiteSpace(search))
		{
			var s = search.Trim();
			q = q.Where(u => u.FirstName.Contains(s) || (u.LastName != null && u.LastName.Contains(s)) || (u.UniqueId != null && u.UniqueId.Contains(s)));
		}
		var data = await q.OrderBy(u => u.FirstName).Take(20)
			.Select(u => new WorkflowUserLookupDto
			{
				Id = u.Id,
				Name = u.LastName != null && u.LastName != "" ? u.LastName : u.FirstName,
				Code = u.UniqueId,
				JobName = u.JobName
			})
			.ToListAsync();
		return ResponseDTO.Succeeded("Done", data);
	}

	// =============================================================== helpers

	private IQueryable<WorkflowDelegationDto> Project(IQueryable<WorkflowDelegation> q) =>
		q.Select(d => new WorkflowDelegationDto
		{
			Id = d.Id,
			DelegatorUserId = d.DelegatorUserId,
			DelegatorName = _db.Users.IgnoreQueryFilters().Where(u => u.Id == d.DelegatorUserId).Select(u => u.LastName != null && u.LastName != "" ? u.LastName : u.FirstName).FirstOrDefault() ?? "",
			DelegateUserId = d.DelegateUserId,
			DelegateName = _db.Users.IgnoreQueryFilters().Where(u => u.Id == d.DelegateUserId).Select(u => u.LastName != null && u.LastName != "" ? u.LastName : u.FirstName).FirstOrDefault() ?? "",
			FromDate = d.FromDate,
			ToDate = d.ToDate,
			TargetEntity = d.TargetEntity,
			IncludeRoleTasks = d.IncludeRoleTasks,
			Reason = d.Reason,
			IsActive = d.IsActive,
			CreatedAt = d.CreatedAt,
			RevokedAt = d.RevokedAt,
			ActionsCount = _db.WorkflowStepInstances.Count(s => s.DelegationId == d.Id)
		});

	private static void Finish(WorkflowDelegationDto d)
	{
		var today = DateTime.Today;
		d.State = !d.IsActive ? "Revoked" : d.FromDate.Date > today ? "Scheduled" : d.ToDate.Date < today ? "Expired" : "Active";
		d.TargetEntityName = d.TargetEntity == null ? "All requests" : WorkflowEntityRegistry.DisplayName(d.TargetEntity);
	}

	private async Task<string> NameOf(int userId) =>
		await _db.Users.Where(u => u.Id == userId).Select(u => u.LastName != null && u.LastName != "" ? u.LastName : u.FirstName).FirstOrDefaultAsync() ?? "";

	private async Task SafePush(int userId, string message)
	{
		try { await _push.SendPushToUser(userId, message, "Approval delegation", NotiTypeEnum.Workflow); }
		catch { /* notification must not break the operation */ }
	}
}

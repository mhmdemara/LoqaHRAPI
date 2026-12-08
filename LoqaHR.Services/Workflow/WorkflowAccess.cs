using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.WorkFlow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Workflow;

/// <summary>Who may act on a pending step: assignee, role member, delegate, or HR/admin override.</summary>
public enum WorkflowActorKind
{
    None = 0,
    Assignee = 1,
    RoleMember = 2,
    Delegate = 3,
    Override = 4
}

public sealed class WorkflowActorCheck
{
    public WorkflowActorKind Kind { get; init; }
    public bool CanAct => Kind != WorkflowActorKind.None;
    public int? OnBehalfOfUserId { get; init; }
    public int? DelegationId { get; init; }
    public string? Reason { get; init; }
}

/// <summary>Shared role / delegation queries used by the engine, the approval list and the delegation service.</summary>
public static class WorkflowAccess
{
    /// <summary>Roles that can act on any pending step (they already see everything in allPendingRequests).</summary>
    public static readonly string[] OverrideRoles = { "admin", "superadmin", "hr" };

    public static Task<List<string>> GetUserRolesAsync(AppDbContext db, int userId) =>
        (from ur in db.UserRoles
         join r in db.Roles on ur.RoleId equals r.Id
         where ur.UserId == userId
         select r.Name!).ToListAsync();

    public static Task<bool> IsInRoleAsync(AppDbContext db, int userId, string role) =>
        (from ur in db.UserRoles
         join r in db.Roles on ur.RoleId equals r.Id
         where ur.UserId == userId && r.Name == role
         select ur.UserId).AnyAsync();

    /// <summary>Delegations active on <paramref name="day"/> (date part only).</summary>
    public static IQueryable<WorkflowDelegation> ActiveOn(AppDbContext db, DateTime day)
    {
        var d = day.Date;
        return db.WorkflowDelegations.Where(x => x.IsActive && x.FromDate <= d && x.ToDate >= d);
    }

    public static async Task<WorkflowActorCheck> CheckAsync(AppDbContext db, WorkflowStepInstance step, string targetEntity, int userId)
    {
        if (step.RequesterUserId == userId)
            return new WorkflowActorCheck { Kind = WorkflowActorKind.None, Reason = "You can not approve your own request." };

        if (step.AssignedToUserId == userId)
            return new WorkflowActorCheck { Kind = WorkflowActorKind.Assignee };

        var roles = await GetUserRolesAsync(db, userId);
        if (!string.IsNullOrEmpty(step.AssignedRole) && roles.Any(r => string.Equals(r, step.AssignedRole, StringComparison.OrdinalIgnoreCase)))
            return new WorkflowActorCheck { Kind = WorkflowActorKind.RoleMember };

        var delegation = await FindDelegationAsync(db, step, targetEntity, userId, DateTime.Today);
        if (delegation != null)
            return new WorkflowActorCheck
            {
                Kind = WorkflowActorKind.Delegate,
                DelegationId = delegation.Id,
                OnBehalfOfUserId = delegation.DelegatorUserId
            };

        if (roles.Any(r => OverrideRoles.Contains(r, StringComparer.OrdinalIgnoreCase)))
            return new WorkflowActorCheck { Kind = WorkflowActorKind.Override };

        return new WorkflowActorCheck { Kind = WorkflowActorKind.None, Reason = "You are not authorized to act on this step." };
    }

    /// <summary>Delegation that lets <paramref name="userId"/> act on the step (no chaining: A->B->C does not give C the tasks of A).</summary>
    public static async Task<WorkflowDelegation?> FindDelegationAsync(AppDbContext db, WorkflowStepInstance step, string targetEntity, int userId, DateTime day)
    {
        var candidates = await ActiveOn(db, day)
            .Where(d => d.DelegateUserId == userId && (d.TargetEntity == null || d.TargetEntity == "" || d.TargetEntity == targetEntity))
            .OrderBy(d => d.Id)
            .ToListAsync();
        if (candidates.Count == 0) return null;

        if (step.AssignedToUserId.HasValue)
        {
            var direct = candidates.FirstOrDefault(d => d.DelegatorUserId == step.AssignedToUserId.Value);
            if (direct != null) return direct;
        }

        if (!string.IsNullOrEmpty(step.AssignedRole))
        {
            foreach (var d in candidates.Where(c => c.IncludeRoleTasks))
                if (await IsInRoleAsync(db, d.DelegatorUserId, step.AssignedRole))
                    return d;
        }

        return null;
    }

    /// <summary>Delegates who should also be notified when a step is assigned to <paramref name="delegatorUserId"/>.</summary>
    public static Task<List<int>> DelegatesOfAsync(AppDbContext db, int delegatorUserId, string targetEntity, DateTime day) =>
        ActiveOn(db, day)
            .Where(d => d.DelegatorUserId == delegatorUserId && (d.TargetEntity == null || d.TargetEntity == "" || d.TargetEntity == targetEntity))
            .Select(d => d.DelegateUserId)
            .Distinct()
            .ToListAsync();
}

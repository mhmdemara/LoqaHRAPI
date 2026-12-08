using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.WorkFlow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Workflow;

/// <summary>
/// Workflow definitions are per tenant (WorkflowTypes.TenantId).
/// A tenant created after the WorkflowTenant migration has no workflow yet: this class gives it the
/// default workflow of each request type = one step "direct manager", which HR can then edit in
/// Workflow management (the editor saves a new version).
///
///   await WorkflowTenantSetup.EnsureAllTypesAsync(db, newTenantId);   // e.g. right after creating a tenant
///
/// StartWorkflowAsync also calls EnsureTypeAsync, so requests of a new tenant never fail with
/// "No active workflow".
/// </summary>
public static class WorkflowTenantSetup
{
	/// <summary>Creates the missing default workflows of a tenant. Returns how many were created.</summary>
	public static async Task<int> EnsureAllTypesAsync(AppDbContext db, int tenantId)
	{
		if (tenantId <= 0) return 0;
		var existing = await db.WorkflowTypes.IgnoreQueryFilters()
			.Where(t => t.TenantId == tenantId)
			.Select(t => t.TargetEntity)
			.ToListAsync();
		var have = new HashSet<string>(existing, System.StringComparer.OrdinalIgnoreCase);

		int created = 0;
		foreach (var entry in WorkflowEntityRegistry.All.Where(e => !have.Contains(e.Name)))
		{
			AddDefault(db, tenantId, entry.Name, entry.DisplayName);
			created++;
		}
		if (created > 0) await db.SaveChangesAsync();
		return created;
	}

	/// <summary>
	/// Default workflow of one request type for the requester's tenant, when that tenant has none.
	/// Returns null when the type exists but is inactive (HR turned it off) or the tenant is unknown.
	/// </summary>
	public static async Task<WorkflowType?> EnsureTypeAsync(AppDbContext db, string entityName, int requesterUserId)
	{
		var entry = WorkflowEntityRegistry.Find(entityName);
		if (entry == null) return null;

		int? tenantId = await db.Users.IgnoreQueryFilters()
			.Where(u => u.Id == requesterUserId)
			.Select(u => u.TenantId)
			.FirstOrDefaultAsync();
		if (tenantId is not int tid || tid <= 0) return null;

		if (await db.WorkflowTypes.IgnoreQueryFilters().AnyAsync(t => t.TenantId == tid && t.TargetEntity == entry.Name))
			return null; // exists (inactive) -> keep HR's choice

		var type = AddDefault(db, tid, entry.Name, entry.DisplayName);
		await db.SaveChangesAsync();
		return type;
	}

	private static WorkflowType AddDefault(AppDbContext db, int tenantId, string entityName, string displayName)
	{
		var type = new WorkflowType
		{
			TenantId = tenantId,
			Name = displayName,
			TargetEntity = entityName,
			IsActive = true,
			Steps = new List<WorkflowStep>()
		};
		type.Steps.Add(new WorkflowStep
		{
			TenantId = tenantId,
			WorkflowType = type,
			StepOrder = 1,
			ManagerLevel = 1,
			IsFinalStep = true,
			Version = 1,
			IsActive = true
		});
		db.WorkflowTypes.Add(type);
		return type;
	}
}

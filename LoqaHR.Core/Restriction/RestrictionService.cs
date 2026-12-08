using LoqaHR.Access.DbContext;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Core.Restriction
{
    public class RestrictionService : IRestriction
    {
        private readonly AppDbContext _context;

        public RestrictionService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> CanAddTeamMember(int tenantId, int teamId)
        {
            var createdEmployees = await _context.Users
                 .IgnoreQueryFilters()
                 .CountAsync(x => x.TenantId == tenantId  && x.Team != null && x.TeamId == teamId);

            return createdEmployees < await GetMaxAllowedEmployePerTeams(tenantId);
        }

        public async Task<bool> CanCreateAdmin(int tenantId)
        {
            var createdAdmins = await _context.Users
                 .IgnoreQueryFilters()
                 .CountAsync(x => x.TenantId == tenantId &&  x.Team == null);

            return createdAdmins < await GetMaxAllowedAdmins(tenantId);
        }

        public async Task<bool> CanCreateClient(int tenantId)
        {
            var createdClients = await _context.Clients
                 .IgnoreQueryFilters()
                 .CountAsync(x => x.TenantId == tenantId);
            var maxClients = await GetMaxAllowedClients(tenantId);
            return createdClients < maxClients;
        }

        public async Task<bool> CanCreateEmployee(int tenantId)
        {
            var createdEmployees = await _context.Users
                  .IgnoreQueryFilters()
                  .CountAsync(x => x.TenantId == tenantId && x.Team != null);

            return createdEmployees < await GetMaxAllowedEmployees(tenantId);
        }

        public async Task<bool> CanCreateTeam(int tenantId)
        {
            var createdTeams = await _context.Teams
                .IgnoreQueryFilters()
                .CountAsync(x => x.TenantId == tenantId);

            return createdTeams < await GetMaxAllowedTeams(tenantId);
        }

        public async Task<int> GetMaxAllowedAdmins(int tenantId)
        {
            var tenant = await _context.Tenants
                 .Include(x => x.Plan)
                 .FirstOrDefaultAsync(x => x.Id == tenantId);

            if (tenant == null || tenant.Plan == null)
                return 0;

            return tenant.Plan.MaxAdminAccount;
        }

        public async Task<int> GetMaxAllowedClients(int tenantId)
        {
            var tenant = await _context.Tenants
                 .Include(x => x.Plan)
                 .FirstOrDefaultAsync(x => x.Id == tenantId);

            if (tenant == null || tenant.Plan == null)
                return 0;

            return tenant.Plan.MaxClients;
        }

        public async Task<int> GetMaxAllowedEmployees(int tenantId)
        {
            var tenant = await _context.Tenants
                 .Include(x => x.Plan)
                 .FirstOrDefaultAsync(x => x.Id == tenantId);

            if (tenant == null || tenant.Plan == null)
                return 0;

            return tenant.Plan.MaxEmployeesAllowed;
        }

        public async Task<int> GetMaxAllowedEmployePerTeams(int tenantId)
        {
            var tenant = await _context.Tenants
                 .Include(x => x.Plan)
                 .FirstOrDefaultAsync(x => x.Id == tenantId);

            if (tenant == null || tenant.Plan == null)
                return 0;

            return tenant.Plan.MaxPersonAllowedPerTeam;
        }

        public async Task<int> GetMaxAllowedTeams(int tenantId)
        {
            var tenant = await _context.Tenants
                 .Include(x => x.Plan)
                 .FirstOrDefaultAsync(x => x.Id == tenantId);

            if (tenant == null || tenant.Plan == null)
                return 0;

            return tenant.Plan.MaxTeamsAllowed;
        }
    }
}

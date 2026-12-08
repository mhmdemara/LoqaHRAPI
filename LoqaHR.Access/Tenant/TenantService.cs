using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;
namespace LoqaHR.Access.Tenant
{
    public class TenantService : ITenant
    {

        protected readonly IHttpContextAccessor _httpContext;

        public TenantService(IHttpContextAccessor httpContext)
        {
            _httpContext = httpContext;
        }

        public string Tenant { get; private set; } = Tenants.Internet;

        public int ClearTenant()
        {
            return 0;
        }

        public int SetDefualtTenant(int tenantId = 0)
        {
            StringValues value = "";
            try
            {
                if (tenantId != 0)
                    return tenantId;
                var user = _httpContext.HttpContext?.User ?? null;

                var NewHeadertenant = _httpContext.HttpContext?.Request?.Headers?.TryGetValue("TenantId", out value);
                var tenantClaim = user?.Claims?.FirstOrDefault(x => x.Type == "tenantId")?.Value ?? string.Empty;
                var IsSuperAdmin = user?.IsInRole("superadmin") ?? false;
                var IsTenantAdmin = user?.IsInRole("admin") ?? false;

                int headerId = int.TryParse(value, out var HeaderId) ? HeaderId : 0;
                int claimTenantId = int.TryParse(tenantClaim, out var ClaimId) ? ClaimId : 0;


                // if (IsSuperAdmin  || (IsTenantAdmin && tenantId != 0 && tenantId == claimTenantId))
                //   return tenantId;

                if (!IsSuperAdmin && headerId != claimTenantId && claimTenantId != 0)
                    return claimTenantId;

                if (headerId != 0)
                    return headerId;
                if (claimTenantId != 0)
                    return claimTenantId;
                return 1;
            }
            catch
            {
                return int.TryParse(value, out var HeaderId) ? HeaderId : 1;
            }
        }

        /*
        public int SetDefaultTenant(int tenantId = 0)
        {
            var context = _httpContext.HttpContext ?? throw new InvalidOperationException("HttpContext is not available.");

            var user = context.User;

            int claimTenantId = int.TryParse( user.Claims.FirstOrDefault(x => x.Type == "tenantId")?.Value,
                                               out var claimId) ? claimId : 0;

            int headerTenantId = int.TryParse( context.Request.Headers["TenantId"].ToString(),
                                               out var headerId) ? headerId : 0;

            bool isSuperAdmin = user.IsInRole("superadmin");
            bool isTenantAdmin = user.IsInRole("admin");

            int requestedTenantId = tenantId != 0 ? tenantId : headerTenantId;

            // SuperAdmin
            if (isSuperAdmin)
                return requestedTenantId != 0 ? requestedTenantId : claimTenantId;

            // Tenant Admin - Initial Tenant Creation
            if (isTenantAdmin && claimTenantId == 0)
            {
                return requestedTenantId;
            }

            // All users with an assigned Tenant
            if (claimTenantId == 0)
                throw new UnauthorizedAccessException(
                    "User is not assigned to a Tenant.");

            if (requestedTenantId != 0 && requestedTenantId != claimTenantId)
            {
                throw new UnauthorizedAccessException(
                    "You cannot access another Tenant.");
            }

            return claimTenantId;
        }
        */

    }
}

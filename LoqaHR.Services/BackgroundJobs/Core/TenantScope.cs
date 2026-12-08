using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.BackgroundJobs.Core
{
    /// <summary>
    /// Runs background work "as" one company.
    /// AppDbContext takes its company from the request (TenantService reads the TenantId header). A background job
    /// has no request, so without this every query would see company 1 only and new rows would be saved under it.
    /// This sets a request that carries only the TenantId header, then opens a fresh scope, so the AppDbContext and
    /// every service resolved inside see that company.
    /// </summary>
    public static class TenantScope
    {
        public static async Task RunAsync(IServiceProvider services, int tenantId, Func<IServiceProvider, Task> work)
        {
            var accessor = services.GetRequiredService<IHttpContextAccessor>();
            var previous = accessor.HttpContext;
            var context = new DefaultHttpContext();
            context.Request.Headers["TenantId"] = tenantId.ToString();
            accessor.HttpContext = context;
            try
            {
                using var scope = services.GetRequiredService<IServiceScopeFactory>().CreateScope();
                await work(scope.ServiceProvider);
            }
            finally
            {
                accessor.HttpContext = previous;
            }
        }
    }
}

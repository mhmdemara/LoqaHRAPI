using LoqaHR.Access.DbContext;
using LoqaHR.Access.Tenant;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Tests;

/// <summary>An in-memory AppDbContext for company 1 (a fresh database per test).</summary>
public static class TestDb
{
    public const int Tenant = 1;

    public static AppDbContext Create(string? name = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString(), b => b.EnableNullChecks(false))
            .Options;
        return new AppDbContext(options, new FixedTenant(), new HttpContextAccessor());
    }

    private sealed class FixedTenant : ITenant
    {
        public string Tenant => TestDb.Tenant.ToString();
        public int SetDefualtTenant(int tenantId = 0) => tenantId != 0 ? tenantId : TestDb.Tenant;
        public int ClearTenant() => TestDb.Tenant;
    }
}

using LoqaHR.Access.Dtos;

namespace LoqaHR.Access.Tenant
{
    public interface ITenant
    {
        string Tenant { get; }

        int SetDefualtTenant(int tenantId = 0);

        int ClearTenant();
    }
}

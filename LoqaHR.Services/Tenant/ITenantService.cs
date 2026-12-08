using LoqaHR.Access.Dtos;

namespace LoqaHR.Services.Tenant
{
    public interface ITenantService
    {
        Task<ResponseDTO> Get();

        Task<ResponseDTO> CreateDefualtData(int userID, int TenantId);

        Task<int> CreateVacationTypeData(int userID, int TenantId);
    }
}

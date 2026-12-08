
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.BankInstallation;

namespace LoqaHR.Services.BankInstallation
{
    public interface IBankInstallation
    {
        Task<ResponseDTO> GetRequests(int userId);

        Task<ResponseDTO> GetERPBankInstallation();
        Task<ResponseDTO> CreateRequest(int userId, CreateBankInstallationRequest request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateBankInstallationRequest request);

        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}


using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.WorkerBank;

namespace LoqaHR.Services.WorkerBank
{
    public interface IWorkerBank
    {
        Task<ResponseDTO> GetRequests(int userId);

        Task<ResponseDTO> CreateRequest(int userId, CreateWorkerBankRequest request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateWorkerBankRequest request);

        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

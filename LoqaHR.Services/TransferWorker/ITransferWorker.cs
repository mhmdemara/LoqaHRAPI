
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.WorkerBank;

namespace LoqaHR.Services.TransferWorker
{
    public interface ITransferWorker
    {
        Task<ResponseDTO> GetRequests(int userId);
        Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0);
        Task<ResponseDTO> GetLastRequestByUser(int userId);

        Task<ResponseDTO> CreateRequest(int userId,CreateTransferWorkerRequest request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateTransferWorkerRequest request);

        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

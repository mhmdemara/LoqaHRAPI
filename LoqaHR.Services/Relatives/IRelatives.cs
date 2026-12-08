using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.WorkerRelatives;

namespace LoqaHR.Services.Relatives
{
    public interface IRelatives
    {

        Task<ResponseDTO> GetRequests(int userId);

        Task<ResponseDTO> CreateRequest(int userId, CreateRelativesRequest request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateRelativesRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

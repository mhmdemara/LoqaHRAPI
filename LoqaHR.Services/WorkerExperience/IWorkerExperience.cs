using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.WorkerExperience;

namespace LoqaHR.Services.WorkerExperience
{
    public interface IWorkerExperience
    {
        Task<ResponseDTO> GetWorkerExperienceRequests(int userId);

        Task<ResponseDTO> CreateWorkerExperienceRequest(int userId, CreateWorkerExperienceRequest request);

        Task<ResponseDTO> UpdateWorkerExperienceRequest(int userId, UpdateWorkerExperienceRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

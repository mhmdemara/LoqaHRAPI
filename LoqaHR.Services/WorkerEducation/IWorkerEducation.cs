using LoqaHR.Access.Dtos;
using LoqaHR.Dtos;
using LoqaHR.Dtos.WorkerEducation;

namespace LoqaHR.Services.WorkerEducation
{
    public interface IWorkerEducation
    {
        Task<List<DropDownListDto>> GetEducation();

        Task<ResponseDTO> GetWorkerEducationRequests(int userId);

        Task<ResponseDTO> CreateWorkerEducationRequest(int userId, CreateWorkerEducationRequest request);

        Task<ResponseDTO> UpdateWorkerEducationRequest(int userId, UpdateWorkerEducationRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

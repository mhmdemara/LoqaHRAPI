using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Training;

namespace LoqaHR.Services.Training
{
    public interface ITraining
    {
        Task<ResponseDTO> GetTrainingTypes();

        Task<ResponseDTO> GetTrainingRequests(int userId);


        Task<ResponseDTO> GetRequestById(int ReqId, int userId = 0);
        Task<ResponseDTO> CreateTrainingRequest(int userId, CreateTrainingRequest request);


        Task<ResponseDTO> UpdateTrainingRequest(int userId, UpdateTrainingRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task DeleteRequest(int requestId);
    }
}

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos;
using LoqaHR.Dtos.WorkerSkills;

namespace LoqaHR.Services.WorkerSkills
{
    public interface IWorkerSkills
    {
        Task<List<DropDownListDto>> GetSkills();
        Task<List<DropDownListDto>> GetRatingLevel();

        Task<ResponseDTO> GetWorkerSkillsRequests(int userId);

        Task<ResponseDTO> CreateWorkerSkillsRequest(int userId, CreateWorkerSkillsRequest request);

        Task<ResponseDTO> UpdateWorkerSkillsRequest(int userId, UpdateWorkerSkillsRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

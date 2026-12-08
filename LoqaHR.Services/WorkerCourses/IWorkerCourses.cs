using LoqaHR.Access.Dtos;
using LoqaHR.Dtos;
using LoqaHR.Dtos.WorkerCourses;

namespace LoqaHR.Services.WorkerCourses
{
    public interface IWorkerCourses
    {
        Task<List<DropDownListDto>> GetCourses();

        Task<ResponseDTO> GetWorkerCoursesRequests(int userId);

        Task<ResponseDTO> CreateWorkerCoursesRequest(int userId, CreateWorkerCoursesRequest request);

        Task<ResponseDTO> UpdateWorkerCoursesRequest(int userId, UpdateWorkerCoursesRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

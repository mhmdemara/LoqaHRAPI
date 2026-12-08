

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Todo;

namespace LoqaHR.Services.Todo
{
    public interface ITodo
    {
        Task<ResponseDTO> GetRequests(int userId);

        Task<ResponseDTO> CreateRequest(int userId, CreateTodoRequest request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateTodoRequest request);

        Task<ResponseDTO> UpdateStatus(int userId, int requestId);
        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

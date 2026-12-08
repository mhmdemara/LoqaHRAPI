using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.RequestTypes;

namespace LoqaHR.Services.RequestTypes
{
    public interface IExpenseType
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> GetByID(int id);

        Task<ResponseDTO> CreateNew(int userId, CreateExpenseType request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateExpenseType request);

        Task<ResponseDTO> DeleteRequest(int id);
    }
}

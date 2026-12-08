using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.RequestTypes;

namespace LoqaHR.Services.RequestTypes
{
    public interface ILeaveType
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> GetByID(int id);

        Task<ResponseDTO> CreateNew(int userId, CreateLeaveType request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateLeaveType request);

        Task<ResponseDTO> DeleteRequest(int id);
    }
}

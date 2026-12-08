using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.RequestTypes;

namespace LoqaHR.Services.RequestTypes
{
    public interface IResignationType
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> GetByID(int id);

        Task<ResponseDTO> CreateNew(int userId, CreateResignationType request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateResignationType request);

        Task<ResponseDTO> DeleteRequest(int id);
    }
}

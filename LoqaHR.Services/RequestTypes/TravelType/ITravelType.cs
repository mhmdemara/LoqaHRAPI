using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.RequestTypes;

namespace LoqaHR.Services.RequestTypes
{
    public interface ITravelType
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> GetByID(int id);

        Task<ResponseDTO> CreateNew(int userId, CreateTravelType request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateTravelType request);

        Task<ResponseDTO> DeleteRequest(int id);
    }
}

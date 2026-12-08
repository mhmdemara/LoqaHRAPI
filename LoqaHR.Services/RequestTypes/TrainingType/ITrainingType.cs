using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.RequestTypes;

namespace LoqaHR.Services.RequestTypes
{
    public interface ITrainingType
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> GetByID(int id);

        Task<ResponseDTO> CreateNew(int userId, CreateTrainingType request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateTrainingType request);

        Task<ResponseDTO> DeleteRequest(int id);
    }
}

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.RequestTypes;

namespace LoqaHR.Services.RequestTypes
{
    public interface ILoanType
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> GetByID(int id);

        Task<ResponseDTO> CreateNew(int userId, CreateLoanType request);

        Task<ResponseDTO> UpdateRequest(int userId, UpdateLoanType request);

        Task<ResponseDTO> DeleteRequest(int id);
    }
}

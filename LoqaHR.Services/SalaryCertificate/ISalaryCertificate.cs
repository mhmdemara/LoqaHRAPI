using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.SalaryCertificate;

namespace LoqaHR.Services.SalaryCertificate
{
    public interface ISalaryCertificate
    {
        Task<ResponseDTO> GetAll(int userId);
        Task<ResponseDTO> GetPendding();
        Task<ResponseDTO> GetLetterType();
        Task<ResponseDTO> GetByID(int id);
        Task<ResponseDTO> CreateNew(int userId, CreateSalaryCertificate request);

        Task<ResponseDTO> SendToERP();
        Task<ResponseDTO> UpdateRequest(int userId, UpdateSalaryCertificate request);
        

        Task DeleteRequest(int requestId);

    }
}

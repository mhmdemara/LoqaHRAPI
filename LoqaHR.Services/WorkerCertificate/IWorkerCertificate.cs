using LoqaHR.Access.Dtos;
using LoqaHR.Dtos;
using LoqaHR.Dtos.WorkerCertificate;

namespace LoqaHR.Services.WorkerCertificate
{
    public interface IWorkerCertificate
    {
        Task<List<DropDownListDto>> GetCertificateType();

        Task<ResponseDTO> GetWorkerCertificateRequests(int userId);

        Task<ResponseDTO> CreateWorkerCertificateRequest(int userId, CreateWorkerCertificateRequest request);

        Task<ResponseDTO> UpdateWorkerCertificateRequest(int userId, UpdateWorkerCertificateRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Resignation;

namespace LoqaHR.Services.Resignation
{
    public interface IResignation
    {
        Task<ResponseDTO> GetResignationTypes();

        Task<ResponseDTO> GetResignationRequests(int userId = 0);

        Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0);

        Task<ResponseDTO> GetRequestByUser(int? userId = 0);
        Task<ResponseDTO> CreateResignationRequest(CreateResignationRequest request);

        Task<ResponseDTO> UpdateResignationRequest(UpdateResignationRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Clearance;

namespace LoqaHR.Services.Clearance
{
    public interface IClearance
    {
        Task<ResponseDTO> GetAllRequests();

        Task<ResponseDTO> GetAllRequestsERP();
        Task<ResponseDTO> GetRequests(int userId);

        Task<ResponseDTO> GetRequestById(int RequestID , int userId = 0);
        Task<ResponseDTO> CreateRequest(CreateClearanceRequest request);

        Task<ResponseDTO> UpdateRequest(UpdateClearanceRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

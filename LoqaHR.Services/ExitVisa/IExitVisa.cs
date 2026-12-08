

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.ExitVisa;

namespace LoqaHR.Services.ExitVisa
{
    public interface IExitVisa
    {

        Task<ResponseDTO> GetExitVisaRequests(int userId);

        Task<ResponseDTO> GetRequestById(int ReqId ,int userId = 0);
        Task<ResponseDTO> CreateExitVisaRequest(CreateExitVisaRequest request);

        Task<ResponseDTO> UpdateExitVisaRequest(UpdateExitVisaRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

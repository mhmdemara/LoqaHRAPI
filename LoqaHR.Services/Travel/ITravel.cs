using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Travel;
using LoqaHR.Dtos.ViewModels;

namespace LoqaHR.Services.Travel
{
    public interface ITravel
    {
        Task<ResponseDTO> GetTravelTypes();

        Task<ResponseDTO> GetTravelRequests(int userId, TravelFilter filter = null);
        Task<ResponseDTO> GetERPTravelRequests();
        

        Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0);

        Task<ResponseDTO> CreateTravelRequest(CreateTravelRequest request);

        Task<ResponseDTO> UpdateTravelRequest(UpdateTravelRequest request);


        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);
    }
}

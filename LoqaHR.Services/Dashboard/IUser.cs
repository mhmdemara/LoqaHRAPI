using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Account;
using LoqaHR.Dtos.Result;

namespace LoqaHR.Services.Dashboard
{
    public interface IUser
    {
        Task<ResponseDTO> GetAllUsersDDL();

        Task<ResponseDTO> GetHomeAPI();
        Task<ResponseDTO> GetDashboardData(int userId);

        Task<ResponseDTO> GetUserDataByID(int userId);

        Task<ResponseDTO> UpdateAppColor(int userId,ColorRequest request);
    }
}

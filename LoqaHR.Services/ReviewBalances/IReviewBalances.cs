using LoqaHR.Access.Dtos;
using LoqaHR.Access.Identity;

namespace LoqaHR.Services.ReviewBalances
{
    public interface IReviewBalances
    {
        

        Task<ResponseDTO> GetEOSBalance(int userId);

        Task<ResponseDTO> GetVacationBalance(int userId);

        Task<ResponseDTO> GetMainDashboard(int userId);

        Task<ResponseDTO> GetAnnouncement();

        Task<decimal> GetVacationBalanceDays(AppUser users, int _leaveTypeId, DateTime? _untilDate = null);
    }
}

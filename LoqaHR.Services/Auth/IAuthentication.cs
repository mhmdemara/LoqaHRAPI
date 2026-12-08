using LoqaHR.Access.Dtos;
using LoqaHR.Access.Dtos.API_Dtos.ResetPassword;
using LoqaHR.Access.Identity;
using LoqaHR.Dtos.Account;
using LoqaHR.Dtos.Result;

namespace LoqaHR.Services.Auth
{
    public interface IAuthentication
    {
        Task<bool> CheckUserName(string userName);
        Task<AppUser> FindUser(string userName);
        (int CreatedBy, int RequesterId, bool IsAuthorized) CheckRequester(int? requesterId);

        Task<ResponseDTO> ResetPassword(ResetPasswordRequest request);
        Task<ResponseDTO> DisableAccount();
        Task<bool> CheckUserEmail(string email);
        Task<bool> CheckPhoneNumber(string phoneNumber);
        Task<AppUser> FindByPhoneNumber(string phoneNumber);
        string GetUserNameById(int id);
        Task<AppUser?> FindByEmail(string email);
        Task<ResetPasswordDto> AddResetPassword(ResetPasswordDto data);
        Task<ResetPasswordDto> UpdateResetPassword(ResetPasswordDto data);
        Task<LoginResult> Microsoft365Login(string code, string session_state);
    }
}

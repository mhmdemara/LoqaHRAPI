using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Dtos.API_Dtos.ResetPassword;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Dtos;
using LoqaHR.Dtos.Account;
using LoqaHR.Dtos.Dtos;
using LoqaHR.Dtos.Result;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.JWT;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;

namespace LoqaHR.Services.Auth
{
    public class AuthenticationRepo : IAuthentication
    {
        private readonly AppDbContext _db;
        protected readonly IHttpContextAccessor httpContext;
        private readonly HttpClient _httpClient;
        private readonly AzureAdOptions _azureAd;
        private readonly JWTManager _jWTManager;
        private readonly UserManager<AppUser> _userManager;


        public AuthenticationRepo(AppDbContext db, HttpClient httpClient, IOptions<AzureAdOptions> azureAdOptions, JWTManager jWTManager, UserManager<AppUser> userManager, IHttpContextAccessor httpContext)
        {
            _db = db;
            _httpClient = httpClient;
            _azureAd = azureAdOptions.Value;
            _jWTManager = jWTManager;
            _userManager = userManager;
            this.httpContext = httpContext;
        }



        public async Task<bool> CheckUserName(string userName)
        {
            var _userIsOk = await this.FindUser(userName);
            return _userIsOk != null;

        }

        public async Task<AppUser> FindUser(string userName)
        {
            string newUserName = userName.ToLower();
            var _userIsOk = await _db.Users.AsNoTracking().IgnoreQueryFilters().Where(x =>
               x.UserName == newUserName
            || x.Email == newUserName
            || x.UniqueId == newUserName
            || x.PhoneNumber == newUserName
            ).Include(u => u.ResetPasswords).AsNoTracking().FirstOrDefaultAsync();
            return _userIsOk;

        }

        public async Task<ResponseDTO> ResetPassword(ResetPasswordRequest request)
        {
            string _userName = request.PhoneNumber.Trim();
            var user = await _userManager.Users
            .Include(u => u.ResetPasswords).IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.UserName == _userName
            || x.Email == _userName
            || x.UniqueId == _userName
            || x.PhoneNumber == _userName);

            if (user == null)
                return ResponseDTO.Error("User not exists");
            if (user.Status != UserStatus.Active)
                return ResponseDTO.Error("User not exists");
            //return ResponseDTO.Error("User is banned, please contact administrator");


            var resetPassword = user.ResetPasswords.OrderByDescending(x => x.CreatedAt).FirstOrDefault();

            //if (resetPassword.Otp != request.OTPNumber)
            //  return Ok(ResponseDTO.Error("Wrong OTP"));
            if (resetPassword == null)
                resetPassword = await _db.ResetPassword.OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (!user.ResetPasswords.Any(x => x.CreatedAt.Date == DateTime.Now.Date))
            {
                return ResponseDTO.Error("Invalid request");
            }

            var forgot = user.ResetPasswords
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefault();

            var result = await _userManager.ResetPasswordAsync(user, forgot.Token, request.Password);
            if (!result.Succeeded)
                return ResponseDTO.Error("Something went wrong");

            var _result = ResponseDTO.Succeeded("Password reset successfully");
            return _result;
        }
        public async Task<bool> CheckUserEmail(string email)
        {
            return await _db.Users.AsNoTracking().AnyAsync(x => x.Email == email);
        }

        public async Task<bool> CheckPhoneNumber(string phoneNumber)
        {
            return await _db.Users.AsNoTracking().IgnoreQueryFilters().AnyAsync(x => x.PhoneNumber == phoneNumber);

        }

        public async Task<AppUser> FindByPhoneNumber(string phoneNumber)
        {
            return await _db.Users
                .AsNoTracking().IgnoreQueryFilters()
                .Include(x => x.ResetPasswords)
                .FirstOrDefaultAsync(x => x.PhoneNumber == phoneNumber) ?? null;
        }
        public async Task<AppUser?> FindByEmail(string email)
        {
            return await _db.Users.AsNoTracking().Include(x => x.ResetPasswords).FirstOrDefaultAsync(x => x.Email == email);
        }
        public async Task<ResetPasswordDto> AddResetPassword(ResetPasswordDto data)
        {

            ResetPasswordModel result = new ResetPasswordModel
            {
                UserId = data.UserId,
                Otp = data.Otp,
                Token = data.Token,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };


            await _db.AddAsync(result);
            await _db.SaveChangesAsync();
            return data;
        }

        public async Task<ResetPasswordDto> UpdateResetPassword(ResetPasswordDto data)
        {
            ResetPasswordModel result = new ResetPasswordModel();
            result.IsVerified = data.IsVerified;
            result.UpdatedAt = DateTime.Now;

            _db.Update(result);
            await _db.SaveChangesAsync();
            return data;
        }
        public async Task<LoginResult> Microsoft365Login(string code, string session_state)
        {
            if (string.IsNullOrEmpty(code))
                return new LoginResult { Message = "Missing authorization code" };

            var tokenEndpoint = $"{_azureAd.Instance}{_azureAd.TenantId}/oauth2/v2.0/token";

            var requestBody = new Dictionary<string, string>
            {
                { "client_id", _azureAd.ClientId },
                { "scope", "openid profile email" },
                { "code", code },
                { "redirect_uri", $"https://essapi.mzayasoft.com"}, // Use configured callback
                { "grant_type", "authorization_code" },
                { "client_secret", _azureAd.ClientSecret }
            };

            var requestMessage = new HttpRequestMessage(HttpMethod.Post, tokenEndpoint)
            {
                Content = new FormUrlEncodedContent(requestBody)
            };

            var response = await _httpClient.SendAsync(requestMessage);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return new LoginResult { Message = "Token request failed: " + error };
            }

            var json = await response.Content.ReadAsStringAsync();
            var tokenResponse = System.Text.Json.JsonSerializer.Deserialize<TokenResponse>(json);

            // Decode the id_token
            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(tokenResponse.id_token);

            var oid = jwt.Claims.FirstOrDefault(c => c.Type == "oid")?.Value;
            var email = jwt.Claims.FirstOrDefault(c => c.Type == "preferred_username")?.Value;
            var name = jwt.Claims.FirstOrDefault(c => c.Type == "name")?.Value;

            // check if user email exists in DB then authenticate user and retreive token 

            var user = await FindByEmail(email!);
            if (user == null)
                return new LoginResult { Message = "User Not exist" };

            var result = await _jWTManager.GetAuthTokens(user);
            if (!result.IsSuccess)
                return new LoginResult { Message = result.Message };

            return result;
        }

        public async Task<ResponseDTO> DisableAccount()
        {
            try
            {
                var UserId = httpContext.HttpContext.GetUserId();// _httpClient.HttpContext.GetUserId();

                var user = await _userManager.FindByIdAsync(UserId.ToString());
                if (user == null)
                {
                    return ResponseDTO.Error(message: "Invalid credentials");
                }
                user.Status = UserStatus.InActive;
                _db.Users.Update(user);
                await _db.SaveChangesAsync();

                RefreshTokenRequestModel _refData = new RefreshTokenRequestModel
                {
                    UserName = user.UserName,
                };
                // إلغاء كل الجلسات المفتوحة لليوزر
                await _jWTManager.RevokeTokenAsync(_refData);
                return ResponseDTO.Succeeded("Account Has been Deleted" , _data: user);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(message: $"Invalid {ex.Message}");
            }
        }

        public string GetUserNameById(int id)
        {
            var res = _db.Users.Include(r => r.Parent).AsNoTracking().IgnoreQueryFilters().FirstOrDefault(x => x.Id == id);
            if (res == null)
            {
                /*if (roleId != "")
                {
                    var roleData = _db.Roles.AsNoTracking().Where(r => r.Name == roleId).FirstOrDefault();
                    //var _userRoles = _db.UserRoles.AsNoTracking().Where(r => r.RoleId == roleData.Id);
                    return roleData.Name;
                }*/
                return string.Empty;
            }
            else
            {
                return res.GetFullName();
            }
        }

        public (int CreatedBy, int RequesterId, bool IsAuthorized) CheckRequester(int? requesterId)
        {
            var createdBy = httpContext.HttpContext.GetUserId();
            var isHRRole = httpContext.HttpContext.User.IsInRole("hr") || httpContext.HttpContext.User.IsInRole("HISAPI");

            if (!requesterId.HasValue || requesterId == 0)
                return (createdBy, createdBy, true);

            if (requesterId == createdBy || isHRRole)
                return (createdBy, requesterId.Value, true);

            return (createdBy, createdBy, false);
        }
    }
}

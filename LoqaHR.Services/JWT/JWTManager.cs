using LoqaHR.Access;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos.API_Dtos.ResetPassword;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Dtos.Result;
using LoqaHR.Dtos.ViewModels.Employee;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace LoqaHR.Services.JWT
{
    public class JWTManager
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger _loger;
        private readonly AppDbContext _context;
        //private readonly IAuthentication _authenticationRepo;

        public JWTManager(UserManager<AppUser> userManager,
            IConfiguration configuration,
            AppDbContext context, ILogger loger)
        {
            _userManager = userManager;
            //_authenticationRepo = authentication;
            _configuration = configuration;
            _context = context;
            _loger = loger;
        }

        public async Task<LoginResult> Authenticate(string employeeId, string password)
        {
            try
            {
                var user = await this.FindUser(employeeId);
                if (user == null)
                {
                    return new LoginResult
                    {
                        Message = $"Invalid Employee Id {employeeId}"
                    };
                }

                bool isValidPassword = await _userManager.CheckPasswordAsync(user, password);
                if (!isValidPassword)
                {
                    return new LoginResult
                    {
                        Message = "Wrong Password"
                    };
                }

                if (user.Status != UserStatus.Active)
                    return new LoginResult
                    {
                        Message = "User not exists"
                    };
                var _result = await this.GetAuthTokens(user);
                return _result;
            }
            catch (Exception exp)
            {
                _loger.Log(LogLevel.Error, exp.Message + exp.StackTrace.ToString());
                return new LoginResult
                {
                    Message = $"Error {exp.Message} - inner {exp.InnerException?.Message}"
                };
            }
        }

        public async Task<LoginResult> GetAuthTokens(AppUser user)
        {

            var userRoles = await _userManager.GetRolesAsync(user);

            if (user.Status != UserStatus.Active)
                return new LoginResult
                {
                    Message = "User not exists"
                };

            //if (!userRoles.Any(x => x == UserRoles.Employee))
            if (!userRoles.Any())
            {
                return new LoginResult
                {
                    Message = "You don't have access, please contact administrator"
                };
            }
            var authClaims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.UserName),
                    new Claim(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString()),
                    new Claim("id",user.Id.ToString()),
                    new Claim("tenantId",user.TenantId.ToString())
                };

            foreach (var userRole in userRoles)
            {
                authClaims.Add(new Claim(ClaimTypes.Role, userRole));
            }

            var token = GetToken(authClaims);
            var newRefreshToken = GenerateRefreshToken();
            await SaveRefreshTokenAsync(user.UserName, newRefreshToken);

            return new LoginResult
            {
                IsSuccess = true,
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                RefreshToken = GenerateRefreshToken(),
                FirstName = user.FirstName,
                LastName = user.LastName,
                Id = user.Id,
                EmployeeId = user.UserName,
                EmailId = user.Email,
                PhoneNumber = user.PhoneNumber,
                Status = user.Status,
                Gender = user.Gender,
                Avatar = user?.ImgUrl ?? "-",
                AlternatePhoneNumber = user?.AlternatePhoneNumber ?? "-",
                Address = user?.Address ?? "-",
                TenantId = user?.TenantId.Value,
                PrimaryColor = user?.PrimaryColor != null ? user.PrimaryColor : "#E5E5E5",
                SecondaryColor = user?.SecondaryColor != null ? user.SecondaryColor : "#3E2D95",
                UserRoles = userRoles
            };
        }

        /// <summary>Logout من الجهاز الحالي</summary>
        public async Task<LoginResult> RevokeTokenAsync(RefreshTokenRequestModel request)
        {
            if (string.IsNullOrWhiteSpace(request?.RefreshToken) && string.IsNullOrWhiteSpace(request?.UserName))
                return new LoginResult
                {
                    IsSuccess = false,
                    Message = $"Invalid refresh token"
                };

            //var hash = HashToken(request.RefreshToken);
            var stored = await _context.RefreshTokenTbl.FirstOrDefaultAsync(r => (request.RefreshToken != null && r.RefreshToken == request.RefreshToken) ||
            (request.UserName != null && r.Username == request.UserName));
            if (stored != null && stored.ExpirationDate == null)
            {
                stored.ExpirationDate = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
            return new LoginResult
            {
                IsSuccess = true,
                Message = $"Logged out"
            };
        }
        private string GenerateRefreshToken()
        {
            return Guid.NewGuid().ToString(); // Simple Guid as refresh token
        }

        public async Task<RefreshTokenModel> GetRefreshTokenAsync(string token)
        {
            //var UseName = htt
            return await _context.RefreshTokenTbl.FirstOrDefaultAsync(r => r.RefreshToken == token);
        }

        public async Task SaveRefreshTokenAsync(string username, string refreshToken)
        {
            var refreshTokenRecord = new RefreshTokenModel
            {
                Username = username,
                RefreshToken = refreshToken,
                ExpirationDate = DateTime.UtcNow.AddDays(30) //Example expiration
            };
            _context.RefreshTokenTbl.Add(refreshTokenRecord);
            await _context.SaveChangesAsync();
        }

        public async Task<AppUser?> FindUser(string phoneNumber)
        {
            string newPhonenumber = phoneNumber.Trim().ToLower();
            return await _userManager.Users
                .AsNoTracking().IgnoreQueryFilters()
                .Include(x => x.ResetPasswords)
                .FirstOrDefaultAsync(x => x.Status == UserStatus.Active && (x.PhoneNumber == newPhonenumber || x.UniqueId == newPhonenumber || x.UserName == newPhonenumber || x.Email == phoneNumber)) ?? null;
        }
        public async Task<AppUser?> FindByPhoneNumber(string phoneNumber)
        {
            return await _userManager.Users
                .AsNoTracking()
                .Include(x => x.ResetPasswords)
                .FirstOrDefaultAsync(x => x.Status == UserStatus.Active && x.PhoneNumber == phoneNumber.Trim()) ?? null;
        }


        private JwtSecurityToken GetToken(List<Claim> authClaims)
        {
            var authSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JWT:Secret"]));

            var token = new JwtSecurityToken(
                issuer: _configuration["JWT:ValidIssuer"],
                audience: _configuration["JWT:ValidAudience"],
                expires: DateTime.Now.AddMonths(6),
                claims: authClaims,
                signingCredentials: new SigningCredentials(authSigningKey, SecurityAlgorithms.HmacSha256)
                );

            return token;
        }
    }
}

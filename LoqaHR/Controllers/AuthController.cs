using LoqaHR.Core.Services.Push;
using LoqaHR.Core.SMS;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Dtos.API_Dtos.ResetPassword;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Dtos.Account;
using LoqaHR.Services.Auth;
using LoqaHR.Services.EmailSender;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.JWT;
using LoqaHRAPI.Routes;
using Google.Apis.Auth.OAuth2.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoqaHRAPI.Controllers
{
    /*
     {
  "employeeId": "employee",
  "password": "123456"
} 

    {
  "otpNumber": "64368",
  "phoneNumber": "0573514457",
  "password": "Aa@123456"
}
    */
    [Authorize]
    [ApiController]
    public class AuthController : BaseController
    {
        private readonly JWTManager _jWTManager;
        private readonly IAppEmailSender emailSender;
        private readonly UserManager<AppUser> _userManager;
        private readonly AppDbContext _db;
        private readonly IAuthentication _authenticationRepo;
        private readonly ISMS _smsService;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AuthController(JWTManager jWTManager,
            UserManager<AppUser> userManager,
            AppDbContext db,
            IAuthentication authentication,
            ISMS smsService,
            IWebHostEnvironment webHostEnvironment, IAppEmailSender _emailSender)
        {
            _jWTManager = jWTManager;
            _userManager = userManager;
            _db = db;
            _authenticationRepo = authentication;
            _smsService = smsService;
            _webHostEnvironment = webHostEnvironment;
            emailSender = _emailSender;
        }

        [AllowAnonymous]
        [HttpGet(APIRoutes.Auth.Receive)]
        public async Task<IActionResult> ReceiveCallback([FromQuery] string code, [FromQuery] string session_state)
        {
            if (string.IsNullOrEmpty(code))
                return BadRequest("Missing authorization code");

            var res = _authenticationRepo.Microsoft365Login(code, session_state);

            var _result = ResponseDTO.Succeeded("Done", res);
            return Ok(_result);

        }

        [AllowAnonymous]
        [HttpPost(APIRoutes.Auth.Login)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {

            if (string.IsNullOrEmpty(request.EmployeeId))
                return BadRequest("Employee Id is required");

            if (string.IsNullOrEmpty(request.Password))
                return BadRequest("Password is required");

            if (request.EmployeeId.Length < 5)
                return BadRequest("Employee Id is invalid");

            if (request.Password.Length < 5)
                return BadRequest("Password is invalid");

            var result = await _jWTManager.Authenticate(request.EmployeeId!, request.Password!);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            var _result = ResponseDTO.Succeeded("Done", result);
            return Ok(_result);
        }

        [AllowAnonymous]
        [HttpPost(APIRoutes.Auth.ForgotPassword)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordModel _model)
        {
            if (string.IsNullOrEmpty(_model.PhoneNumber))
                return BadRequest("Phone number is required");

            var user = await _authenticationRepo.FindUser(_model.PhoneNumber.Trim());

            if (user == null)
               return BadRequest("Cannot found this user!!!");
            if (user.Status != UserStatus.Active)
            {
                return BadRequest("User is banned, please contact administrator");
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            Random random = new Random();
            var otp = random.Next(10000, 99999).ToString();

            string _MSG = $"Your otp to reset password is {otp}";
            await _smsService.SendSmsAsync(user.Id, _MSG);

            await emailSender.SendEmailAsync(user.Email, "Hala Meena - Forgot Password", _MSG);

            ResetPasswordDto forgotpassword = new ResetPasswordDto
            {
                UserId = user.Id,
                Otp = otp,
                Token = token
            };

            await _authenticationRepo.AddResetPassword(forgotpassword);
            var _result = ResponseDTO.Succeeded($"OTP has been sent to your Email and phone number");
            return Ok(_result);

        }
        [AllowAnonymous]
        [HttpPost(APIRoutes.Auth.VerifyOtp)]
        public async Task<IActionResult> VerifyOTP([FromBody] VerifyOTPRequest request)
        {

            if (string.IsNullOrEmpty(request.PhoneNumber))
                return BadRequest("Phone number is required");

            var user = await _authenticationRepo.FindUser(request.PhoneNumber.Trim());
            if (user == null)
                return BadRequest("User not exists");
            if (user == null)
                return BadRequest("Cannot found this user!!!");
            if (user.Status != UserStatus.Active)
                return BadRequest("User is banned, please contact administrator");

            if (!user.ResetPasswords.Any(x => x.CreatedAt.Date == DateTime.UtcNow.Date))
                return BadRequest("Invalid request");

            var resetPassword = user.ResetPasswords.OrderByDescending(x => x.CreatedAt).FirstOrDefault();

            if (resetPassword.Otp != request.OTP)
                return BadRequest("Wrong OTP");


            var resetUpdate = await _db.ResetPassword.FirstOrDefaultAsync(x => x.Id == resetPassword.Id);
            resetUpdate.IsVerified = true;
            resetUpdate.UpdatedAt = DateTime.UtcNow;
            _db.Update(resetUpdate);
            await _db.SaveChangesAsync();
            var _result = ResponseDTO.Succeeded("OTP verified");
            return Ok(_result);
        }
        [AllowAnonymous]
        [HttpPost(APIRoutes.Auth.ResetPassword)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            if (string.IsNullOrEmpty(request.PhoneNumber))
                return BadRequest("Employee Id is required");

            if (string.IsNullOrEmpty(request.Password))
                return BadRequest("Password is required");

            if (request.Password.Length < 5)
                return BadRequest("Password is invalid");


            var _result = await _authenticationRepo.ResetPassword(request);
            return Ok(_result);
        }

        [HttpPost(APIRoutes.Auth.ChangePassword)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            var userId = HttpContext.GetUserId();

            if (string.IsNullOrEmpty(request.OldPassword))
            {
                return BadRequest("Current password is required");
            }
            else if (string.IsNullOrEmpty(request.NewPassword))
            {
                return BadRequest("New password is required");
            }

            if (request.NewPassword.Length < 6)
                return BadRequest("New password is invalid");

            var user = await _userManager.FindByIdAsync(userId.ToString());

            if (user == null)
                return Unauthorized();
            if (user.Status != UserStatus.Active)
                return BadRequest("User is banned, please contact administrator");


            if (!await _userManager.CheckPasswordAsync(user, request.OldPassword.Trim()))
                return BadRequest("Current password is invalid");

            var result = await _userManager.ChangePasswordAsync(user, request.OldPassword.Trim(),
            request.NewPassword.Trim());

            if (!result.Succeeded)
                return BadRequest("Something went wrong, please try later");

            var _result = ResponseDTO.Succeeded("Password Changed");
            return Ok(_result);
        }


        [AllowAnonymous]
        [HttpPost(APIRoutes.Auth.CheckUsername)]
        public async Task<IActionResult> CheckUserName([FromBody] string username)
        {
            if (string.IsNullOrEmpty(username))
                return BadRequest("Employee Id is required");

            var result = await _authenticationRepo.CheckUserName(username.ToLower());

            if (!result)
                return BadRequest("User not found");


            var _result = ResponseDTO.Succeeded("User exists");
            return Ok(_result);
        }
        [AllowAnonymous]
        [HttpPost(APIRoutes.Auth.CheckPhoneNumber)]
        public async Task<IActionResult> CheckPhoneNumber([FromBody] string phoneNumber)
        {
            if (string.IsNullOrEmpty(phoneNumber))
                return BadRequest("Phone number is required");

            var result = await _authenticationRepo.CheckPhoneNumber(phoneNumber.Trim());

            if (!result)
                return BadRequest("Phone number not found");

            var _result = ResponseDTO.Succeeded("Phone number exists");
            return Ok(_result);

        }
        [HttpPost(APIRoutes.Auth.UploadUserProfile)]
        public async Task<IActionResult> UploadUserProfile(IFormFile file)
        {
            var user = await _db.Users.Where(x => x.Id == HttpContext.GetUserId()).FirstOrDefaultAsync();

            if (user == null)
                return Unauthorized();

            if (file == null)
                return BadRequest("Invalid file");

            try
            {
                string extension = Path.GetExtension(file.FileName);
                var UniqueFileName = $@"{DateTime.Now.Ticks}" + extension;
                var filePath = $"{_webHostEnvironment.WebRootPath}\\UserProfiles\\{UniqueFileName}";

                // Full path to file in temp location
                if (file.Length > 0)
                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);

                user.ImgUrl = "UserProfiles\\" + UniqueFileName;
                _db.Update(user);
                await _db.SaveChangesAsync();

                var _result = ResponseDTO.Succeeded("user profile updated.");
                return Ok(_result);
            }
            catch (Exception)
            {
                return BadRequest("Something went wrong!");
            }
        }
        [HttpGet(APIRoutes.Auth.DisableAccount)]
        public async Task<ActionResult> DisableAccount()
        {
            var _data = await _authenticationRepo.DisableAccount();
            return Ok(_data);
        }

        [HttpGet(APIRoutes.Auth.DeleteAccount)]
        public async Task<ActionResult> DeleteAccount()
        {
            var _data = await _authenticationRepo.DisableAccount();
            return Ok(_data);
        }

        [HttpPost(APIRoutes.Auth.RefreshToken)]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
        {
            var storedRefreshToken = await _jWTManager.GetRefreshTokenAsync(request.RefreshToken);
            if (storedRefreshToken == null || storedRefreshToken.ExpirationDate < DateTime.UtcNow)
            {
                return Unauthorized("Invalid or expired refresh token.");
            }
            var user = await _authenticationRepo.FindByEmail(storedRefreshToken.Username);
            if(user == null || user.Status != UserStatus.Active)
            {
                return BadRequest("Can not found user or User is banned, please contact administrator!!!");
            }
            // Generate new tokens
            var result = await _jWTManager.GetAuthTokens(user);


            return Ok(result);
        }

        [AllowAnonymous] 
        [HttpPost(APIRoutes.Auth.LogOut)]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestModel request)
          => Ok(await _jWTManager.RevokeTokenAsync(request));

    }
}

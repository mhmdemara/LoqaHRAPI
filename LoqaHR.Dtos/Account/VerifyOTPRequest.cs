

namespace LoqaHR.Dtos.Account
{
    public class VerifyOTPRequest
    {
        public string? PhoneNumber { get; set; }
        public string? OTP { get; set; }
    }

    public class ForgotPasswordModel
    {
        public string? PhoneNumber { get; set; }
    }
}

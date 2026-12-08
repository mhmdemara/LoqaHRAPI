

namespace LoqaHR.Dtos.Account 
{ 
    public class ResetPasswordRequest
    {
        public string? OTPNumber { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Password { get; set; }
    }
}

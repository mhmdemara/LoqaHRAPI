using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Dtos.API_Dtos.ResetPassword
{
    public class ResetPasswordDto
    {
        public int UserId { get; set; }
        public string? Otp { get; set; }
        public string? Token { get; set; }
        public bool IsVerified { get; set; }
    }

    public class RefreshTokenRequestModel
    {
        public string? UserName { get; set; } = default!;
        public string? RefreshToken { get; set; } = default!;
    }
}

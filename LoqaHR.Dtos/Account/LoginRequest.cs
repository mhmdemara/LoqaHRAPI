

namespace LoqaHR.Dtos.Account
{
    public class LoginRequest
    {
        public string? EmployeeId { get; set; }

        public string? Password { get; set; }
    }

    public class ColorRequest
    {
        public string? PrimaryColor { get; set; } = "#E5E5E5";

        public string? SecondaryColor { get; set; } = "#3E2D95";
    }
}

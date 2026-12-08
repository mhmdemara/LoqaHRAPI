using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.Result
{
    public class LoginResult : BaseResult
    {
        public string? Token { get; set; }

        public int Id { get; set; }

        public string RefreshToken { get; set; }
        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        public string? EmailId { get; set; }

        public string? PhoneNumber { get; set; }

        public string? EmployeeId { get; set; }
        public UserStatus Status { get; set; }
        public UserGender Gender { get; set; }
        public string Address { get; set; }
        public string Avatar { get; set; }
        public string AlternatePhoneNumber { get; set; }

        public string? PrimaryColor { get; set; } = "#E5E5E5";

        public DateTime? ValidTo { get; set; } = DateTime.UtcNow.AddDays(2);
        public string? SecondaryColor { get; set; } = "#3E2D95";
        public int? TenantId { get; set; }

        public IList<string> UserRoles {get;set;}
    }
}

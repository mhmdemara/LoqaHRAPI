using LoqaHR.Access.Enum;
using Microsoft.AspNetCore.Http;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Dtos.ViewModels.Employee
{
    public class CreateUpdateEmployeeVM : CreateUpdateEmployee
    {
        public UserGender Gender { get; set; }

        [Display(Name = "Profile Picture")]
        public IFormFile? File { get; set; }
    }

    public class CreateUpdateEmployee
    {
        public int? Id { get; set; } = null;

        [Display(Name = "Team")]
        public int? TeamId { get; set; }

        [Display(Name = "Schedule")]
        public int? ScheduleId { get; set; }

        public int? LeaveTypeId { get; set; }

        [Required, Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Display(Name = "Job Name")]
        public string JobName { get; set; }

        [Required, Display(Name = "Last Name")]
        public string? LastName { get; set; }

        public string? Address { get; set; }

        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "Alternate Number")]
        public string? AlternateNumber { get; set; }

        [DisplayName("Reporting Manager")]
        public int? ParentId { get; set; }

        [Required]
        public string Email { get; set; }

        [Required, MinLength(3), Display(Name = "User Name")]
        public string UserName { get; set; }

        [Display(Name = "Unique Id (Ex. Aadhar, SSN)")]
        public string? UniqueId { get; set; }

        public int? UserGender { get; set; } = 0;
        //public string? UserGender { get; set; } = "Male";

        public string? BranchCode { get; set; } = "";

        public string? DepartmentCode { get; set; } = "";

        public string? BusinessUnitCode { get; set; } = "";

        [Display(Name = "Date Of Joining")]
        public DateTime DateOfJoin { get; set; }

        [Display(Name = "Base Salary Per Month")]
        public decimal? BaseSalary { get; set; } = 0;

        [Display(Name = "Date of birth")]
        public DateTime? Dob { get; set; }

        public string? Designation { get; set; }

        [Display(Name = "Available Leave Count")]
        public int? AvailableLeaveCount { get; set; } = 0;

        [Column(TypeName = "decimal(10, 2)")]
        [Display(Name = "Primary Sales Target")]
        public decimal? PrimarySalesTarget { get; set; } = 0;

        [Column(TypeName = "decimal(10, 2)")]
        [Display(Name = "Secondary Sales Target")]
        public decimal? SecondarySalesTarget { get; set; } = 0;

        public string? ImgUrl { get; set; }

        

        [Required]
        [DataType(DataType.Password)]
        [MinLength(6, ErrorMessage = "Password's length should be atleast 6")]
        public string Password { get; set; }

        [DisplayName("Confirm Password")]
        [Compare("Password", ErrorMessage = "Password and Confirmation Password do not match.")]
        public string ConfirmPassword { get; set; }

        public string GetFullName()
        {
            return FirstName + " " + LastName;
        }

    }

    public class UpdateUserRoles
    {
        public int UserId { get; set; }

        public List<int> UserRolesIds { get; set; }

    }
}

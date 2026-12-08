using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.RequestTypes
{
    /// <summary>Leave type row returned by LeaveType/getall and LeaveType/getbyid.</summary>
    public class LeaveTypeDetailsDto : UpdateLeaveType
    {
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateLeaveType : CreateLeaveType
    {
        public int Id { get; set; }
    }

    public class CreateLeaveType
    {
        public string Name { get; set; } = "";
        public bool IsImgRequired { get; set; }
        public bool WorkingDaysOnly { get; set; }
        public bool DependsOnWorkingDays { get; set; }
        public int PayEvery { get; set; }
        public int Days { get; set; }
        public UserGenderAll? Gender { get; set; } = UserGenderAll.All;
        public int TakeAfter { get; set; }
        public string? ERPCode { get; set; } = "";
    }
}



using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.WorkFlow;

namespace LoqaHR.Dtos.Leave
{
    public class LeaveRequestDto
    {
        public int Id { get; set; }

        public string FromDate { get; set; }

        public string ToDate { get; set; }

        public string LeaveType { get; set; }

        public string Comments { get; set; }

        public int DeductedDays { get; set; } = 0;

        public int TotalAcualDays { get; set; } = 0;

        
        public string Status { get; set; }

        public string Image { get; set; }

        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }

        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }
        public List<StepsDto?> Steps { get; set; }
    }

    public class LeaveBalanceDto
    {
        public int Id { get; set; }

        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }

        public string? JoinDate { get; set; }

        public decimal LeaveBalance { get; set; } = 0;
    }
   
}

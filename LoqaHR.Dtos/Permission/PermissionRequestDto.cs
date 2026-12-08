using LoqaHR.Dtos.ExitVisa;
using LoqaHR.Dtos.Leave;

namespace LoqaHR.Dtos.Permission
{
    public class PermissionRequestDto
    {
        public int Id { get; set; }


        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }
        public string TransDate { get; set; }

        public TimeSpan FromTime { get; set; }

        public TimeSpan ToTime { get; set; }

        public TimeSpan Duration { get; set; }
        public string PermissionType { get; set; }

        public string Comments { get; set; }

        public string Status { get; set; }

        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }
    }
    public class FirstPermissionRequestDto : PermissionRequestDto
    {

        public List<StepsDto?> Steps { get; set; }
    }
    public class CreatePermissionRequest
    {
        public string TransDate { get; set; }
        public string FromTime { get; set; }

        public string ToTime { get; set; }
        public int PermissionTypeID { get; set; }

        public string Comments { get; set; }

        public int? UserId { get; set; } = 0;
    }
    public class UpdatePermissionRequest : CreatePermissionRequest
    {
        public int Id { get; set; }
    }
}

using Microsoft.AspNetCore.Http;

namespace LoqaHR.Dtos.Leave
{
    public class CreateLeaveRequest
    {
        public string FromDate { get; set; }
        public string ToDate { get; set; }
        public int LeaveType { get; set; }
        public string Comments { get; set; }

        public int? UserId { get; set; } = 0;

    }
    public class CreateLeaveRequestWithFile: CreateLeaveRequest
    {
        public IFormFile? DocumentURL { get; set; }
    }

    public class RequestId
    {
        public int Id { get; set; }
    }
}

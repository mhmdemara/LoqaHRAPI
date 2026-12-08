namespace LoqaHR.Dtos.Dtos.Workflow
{
    public class WorkflowSubmitDto
    {
        public string TargetEntity { get; set; }          // e.g., "LeaveRequest"
        public int TargetEntityId { get; set; }           // e.g., LeaveRequest.Id
        public int RequesterUserId { get; set; }
        public int? ManagerUserId { get; set; }
    }
}

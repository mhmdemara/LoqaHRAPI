using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.Workflow;

public class WorkflowInstanceDto
{
    public int Id { get; set; }
    public WorkflowState Status { get; set; }
    public string TargetEntity { get; set; }      // "LeaveRequest"
    public int TargetEntityId { get; set; }
}

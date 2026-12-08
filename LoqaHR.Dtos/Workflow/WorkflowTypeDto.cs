namespace LoqaHR.Dtos.Workflow;

public class WorkflowTypeDto
{
    public int Id { get; set; }
    public string Name { get; set; } // e.g. "Leave Requests"
    public string TargetEntity { get; set; } // e.g. "LeaveRequest"
    public bool IsActive { get; set; } = true;
    public List<WorkFlowStepsDto> WorkflowSteps { get; set; }

}

namespace LoqaHR.Dtos.Workflow;

public class CreateWorkflowTypeDto
{
    public int TypeId { get; set; }
    public List<WorkFlowStepsDto> WorkflowSteps { get; set; } 
}

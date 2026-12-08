using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.WorkFlow;
public class WorkflowInstance : BaseModel
{
    public int WorkflowTypeId { get; set; }
    public WorkflowType WorkflowType { get; set; }

    public int WorkflowVersion { get; set; }
    [MaxLength(120)]
    public string TargetEntity { get; set; }      // "LeaveRequest"
    public int TargetEntityId { get; set; }

    public WorkflowState Status { get; set; } = WorkflowState.PendingApproval;

    public ICollection<WorkflowStepInstance> Steps { get; set; }
}








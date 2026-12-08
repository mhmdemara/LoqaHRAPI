using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.WorkFlow;

public class WorkflowType : BaseModel
{
    [MaxLength(120)]
    public string Name { get; set; } // e.g. "Leave Requests"
    [MaxLength(120)]
    public string TargetEntity { get; set; } // e.g. "LeaveRequest"
    public bool IsActive { get; set; } = true;

    public ICollection<WorkflowStep> Steps { get; set; }
}



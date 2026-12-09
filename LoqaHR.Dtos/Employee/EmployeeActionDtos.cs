using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;

namespace LoqaHR.Dtos.Employee
{
    // ====================================================================== promotion / termination / rehire

    /// <summary>Dates "yyyy-MM-dd".</summary>
    public class CreateEmployeeAction
    {
        public int UserId { get; set; }
        public EmployeeActionKind Kind { get; set; }
        public string? EffectiveDate { get; set; }
        public string? Reason { get; set; }
        public TerminationReason? TerminationReason { get; set; }
        public string? NewJobTitle { get; set; }
        public string? NewDepartmentCode { get; set; }
        public int? NewManagerId { get; set; }
        public decimal? NewBasicSalary { get; set; }
    }

    public class EmployeeActionDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public EmployeeActionKind Kind { get; set; }
        public DateTime EffectiveDate { get; set; }
        public string? Reason { get; set; }
        public TerminationReason? TerminationReason { get; set; }
        public string? NewJobTitle { get; set; }
        public string? NewDepartmentCode { get; set; }
        public string? NewManagerName { get; set; }
        public decimal? NewBasicSalary { get; set; }
        public string? OldJobTitle { get; set; }
        public string? OldDepartmentCode { get; set; }
        public string? OldManagerName { get; set; }
        public decimal? OldBasicSalary { get; set; }
        public RequestStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? RequestedByName { get; set; }
        public DateTime? ApprovedOn { get; set; }
        public DateTime? AppliedAt { get; set; }

        /// <summary>Approved, waiting for its effective date.</summary>
        public bool IsScheduled { get; set; }
    }

    /// <summary>The employee's current job data (to fill the promotion form).</summary>
    public class EmployeeJobDto
    {
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? JobTitle { get; set; }
        public string? DepartmentCode { get; set; }
        public int? ManagerId { get; set; }
        public string? ManagerName { get; set; }
        public decimal? BasicSalary { get; set; }
        public bool IsActive { get; set; }
        public DateTime? DateOfJoining { get; set; }
    }

    // ====================================================================== exit

    public class SubmitExitInterview
    {
        public int Id { get; set; }
        public ExitReason? MainReason { get; set; }
        public int? RateManagement { get; set; }
        public int? RateEnvironment { get; set; }
        public int? RateCompensation { get; set; }
        public int? RateGrowth { get; set; }
        public bool? WouldRecommend { get; set; }
        public bool? WouldReturn { get; set; }
        public string? Comments { get; set; }
    }

    public class ExitInterviewDto : SubmitExitInterview
    {
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public ExitSource Source { get; set; }
        public DateTime LastWorkingDate { get; set; }
        public ExitInterviewStatus Status { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public string? SubmittedByName { get; set; }
    }

    public class SaveHandoverTask
    {
        public int? Id { get; set; }
        public int UserId { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public int? ReceiverId { get; set; }
        public string? DueDate { get; set; }
    }

    public class SetHandoverStatus
    {
        public int Id { get; set; }
        public HandoverStatus Status { get; set; }
        public string? Notes { get; set; }
    }

    public class HandoverTaskDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? LeaverName { get; set; }
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public int? ReceiverId { get; set; }
        public string? ReceiverName { get; set; }
        public DateTime? DueDate { get; set; }
        public HandoverStatus Status { get; set; }
        public DateTime? DoneAt { get; set; }
        public string? DoneByName { get; set; }
        public string? Notes { get; set; }
        public bool IsOverdue { get; set; }
        public bool CanUpdate { get; set; }
        public bool CanEdit { get; set; }
    }

    /// <summary>A leaving employee and where his exit stands.</summary>
    public class LeaverDto
    {
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public string? ManagerName { get; set; }
        public ExitSource Source { get; set; }
        public int SourceId { get; set; }
        public DateTime LastWorkingDate { get; set; }
        public int DaysLeft { get; set; }
        public int? ExitInterviewId { get; set; }
        public ExitInterviewStatus? ExitInterviewStatus { get; set; }
        public int HandoverOpen { get; set; }
        public int HandoverDone { get; set; }
        public string? ClearanceState { get; set; }
        public bool CanManage { get; set; }
    }

    // ====================================================================== provisioning

    public class ProvisioningItemInput
    {
        public ProvisioningKind Kind { get; set; }
        public string? Details { get; set; }
        public OnboardingParty? Party { get; set; }
    }

    public class CreateProvisioningRequest
    {
        public int UserId { get; set; }
        public string? NeededBy { get; set; }
        public string? Notes { get; set; }
        public List<ProvisioningItemInput>? Items { get; set; }
    }

    public class UpdateProvisioningItem
    {
        public int Id { get; set; }
        public ProvisioningItemStatus Status { get; set; }
        public string? Reference { get; set; }
        public string? Notes { get; set; }
    }

    public class ProvisioningItemDto
    {
        public int Id { get; set; }
        public int RequestId { get; set; }
        public ProvisioningKind Kind { get; set; }
        public string? Details { get; set; }
        public OnboardingParty Party { get; set; }
        public ProvisioningItemStatus Status { get; set; }
        public string? Reference { get; set; }
        public string? HandledByName { get; set; }
        public DateTime? HandledAt { get; set; }
        public string? Notes { get; set; }
        public bool CanHandle { get; set; }

        // for the "my items" list
        public int UserId { get; set; }
        public string? WorkerName { get; set; }
        public DateTime NeededBy { get; set; }
    }

    public class ProvisioningRequestDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public DateTime NeededBy { get; set; }
        public string? Notes { get; set; }
        public RequestStatus Status { get; set; }
        public string? RequestedByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public int Done { get; set; }
        public int Total { get; set; }
        public List<ProvisioningItemDto> Items { get; set; } = new();
    }
}

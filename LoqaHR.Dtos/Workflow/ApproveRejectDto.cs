namespace LoqaHR.Dtos.Workflow
{
    public class ApproveRejectDto
    {
        public int StepInstanceId {  get; set; }
        public string Comment { get; set; }
    }

    /// <summary>Approve or reject several waiting steps with one comment.</summary>
    public class BulkActionDto
    {
        public List<int> StepInstanceIds { get; set; } = new();

        /// <summary>Approve or Reject</summary>
        public string Action { get; set; } = "Approve";
        public string Comment { get; set; } = string.Empty;
    }

    public class BulkActionItemDto
    {
        public int StepInstanceId { get; set; }
        public bool Succeeded { get; set; }
        public string? Message { get; set; }
    }

    public class BulkActionResultDto
    {
        public int Succeeded { get; set; }
        public int Failed { get; set; }
        public List<BulkActionItemDto> Items { get; set; } = new();
    }

    /// <summary>Values for the filters of an approvals list (only what is in the list).</summary>
    public class ApprovalFilterOptionsDto
    {
        public List<string> TargetEntities { get; set; } = new();
        public List<ApprovalFilterPersonDto> Requesters { get; set; } = new();
        public List<ApprovalFilterPersonDto> Approvers { get; set; } = new();
    }

    public class ApprovalFilterPersonDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public int Count { get; set; }
    }
}

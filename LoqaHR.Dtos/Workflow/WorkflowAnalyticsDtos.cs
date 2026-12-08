namespace LoqaHR.Dtos.Workflow
{
    /// <summary>Approval-time analytics of a period (requests created in it).</summary>
    public class WorkflowAnalyticsDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }

        public int Requests { get; set; }
        public int Approved { get; set; }
        public int Rejected { get; set; }
        public int Pending { get; set; }
        public int Cancelled { get; set; }

        /// <summary>Average hours from submission to the final decision (decided requests).</summary>
        public double? AvgHoursToDecision { get; set; }

        /// <summary>Average hours an approver took on one step.</summary>
        public double? AvgHoursPerStep { get; set; }

        /// <summary>% of decided steps that had a time limit and were decided in time.</summary>
        public double? OnTimePercent { get; set; }

        public int OverdueNow { get; set; }
        public int Escalations { get; set; }

        public List<WorkflowTypeStatsDto> ByType { get; set; } = new();
        public List<ApproverStatsDto> Approvers { get; set; } = new();
        public List<OverdueStepDto> Overdue { get; set; } = new();
    }

    public class WorkflowTypeStatsDto
    {
        public string TargetEntity { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public int Requests { get; set; }
        public int Approved { get; set; }
        public int Rejected { get; set; }
        public int Pending { get; set; }
        public double? AvgHoursToDecision { get; set; }
        public double? MedianHoursToDecision { get; set; }
        public double? OnTimePercent { get; set; }
        public int OverdueNow { get; set; }
        public int Escalations { get; set; }
    }

    public class ApproverStatsDto
    {
        public int UserId { get; set; }
        public string? Name { get; set; }
        public int Decided { get; set; }
        public double? AvgHours { get; set; }
        public double? OnTimePercent { get; set; }
        public int PendingNow { get; set; }
        public int OverdueNow { get; set; }
    }

    public class OverdueStepDto
    {
        public int StepInstanceId { get; set; }
        public int WorkflowInstanceId { get; set; }
        public string TargetEntity { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public int TargetEntityId { get; set; }
        public string? RequesterName { get; set; }
        public string? AssignedTo { get; set; }
        public DateTime WaitingSince { get; set; }
        public DateTime DueAt { get; set; }
        public double HoursOverdue { get; set; }
        public int EscalationCount { get; set; }
        public string? EscalatedFrom { get; set; }
    }
}

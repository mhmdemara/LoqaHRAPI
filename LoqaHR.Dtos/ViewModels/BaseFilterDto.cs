using LoqaHR.Access.Enum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Dtos.ViewModels
{
    public class BaseFilterDto
    {
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 100;

        public bool? ApplySort { get; set; } = false;
        public string? SortProperty { get; set; }

        public string? SearchProperty { get; set; }
        public bool? IsAscending { get; set; } = false;
    }

    public class AttendanceReportFilter : BaseFilterDto
    {
        public DateTime? TransDate { get; set; }
        public int? ManagerId { get; set; } = null;
        /// <summary>With ManagerId: only his direct reports (default: everyone under him, every level).</summary>
        public bool DirectOnly { get; set; }
    }
    public class AttendanceFilter : BaseFilterDto
    {
        public string? search { get; set; }
        
        public int? Day { get; set; } = null;

        public int? ManagerId { get; set; } = null;
        /// <summary>With ManagerId: only his direct reports (default: everyone under him, every level).</summary>
        public bool DirectOnly { get; set; }
        public int? Month { get; set; } = null;
        public int? Year { get; set; } = null;
    }

    public class LeaveFilter : BaseFilterDto
    {
        public int? LeaveTypeId { get; set; } = null;

        public int? ManagerId { get; set; } = null;

        public DateTime? AsOfDate { get; set; } = DateTime.Now;

    }
    public class ApprovalFilter : BaseFilterDto
    {
        public WorkflowState? WorkflowState { get; set; } = null;

        /// <summary>Request type: the workflow target entity (LeaveRequests, ResignationRequests…).</summary>
        public string? TargetEntity { get; set; } = null;

        /// <summary>Requests of this employee only.</summary>
        public int? RequesterUserId { get; set; } = null;

        /// <summary>HR lists: steps waiting for this approver only.</summary>
        public int? AssignedToUserId { get; set; } = null;
    }
    public class ShiftFilter : BaseFilterDto
    {
        public int? ManagerId { get; set; } = null;

        public int? TeamManagerId { get; set; } = null;

    }
    public class TravelFilter : BaseFilterDto
    {
        public int? TravelToID { get; set; } = null;

    }
}

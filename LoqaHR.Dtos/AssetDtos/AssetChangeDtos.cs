using System;
using System.Collections.Generic;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Assets;
using LoqaHR.Dtos.ViewModels;

namespace LoqaHR.Dtos.AssetDtos
{
    /// <summary>Asset list filter. Email: assets of that employee (responsible employee code or user).</summary>
    public class AssetFilterDto : BaseFilterDto
    {
        public string? Email { get; set; }
        public string? WorkerCode { get; set; }
        public string? Classification { get; set; }
        public AssetPriority? Priority { get; set; }
    }

    /// <summary>
    /// Requested edit of an asset. AssetId identifies the asset and cannot be changed;
    /// AssetGroup, AssetType, AcquisitionDate and the dimensions are financial (D365 only) and are not part of the request.
    /// </summary>
    public class AssetUpdateRequestDto
    {
        public string AssetId { get; set; } = "";
        public string AssetName { get; set; } = "";
        public string? Location { get; set; }
        public string? RoomNumber { get; set; }
        public string? Barcode { get; set; }
        public string? SerialNum { get; set; }
        public string? Make { get; set; }
        public string? Model { get; set; }
        public string? ModelYear { get; set; }
        /// <summary>Employee code of the responsible employee.</summary>
        public string? WorkerCode { get; set; }
        /// <summary>D365 asset major type code.</summary>
        public string? Classification { get; set; }
        public AssetPriority Priority { get; set; } = AssetPriority.None;
        public DateTime? ExpectedDeliveryDate { get; set; }
        public string? Reason { get; set; }
    }

    public class AssetChangeFieldDto
    {
        public string Field { get; set; } = "";
        public string? From { get; set; }
        public string? To { get; set; }
    }

    public class AssetChangeRequestDto
    {
        public int Id { get; set; }
        public int AssetModelId { get; set; }
        public string AssetId { get; set; } = "";
        public string AssetName { get; set; } = "";
        public RequestStatus Status { get; set; }
        public string? Reason { get; set; }
        /// <summary>The approval of a newly created asset (not an edit).</summary>
        public bool IsNewAsset { get; set; }
        public int UserId { get; set; }
        public string? RequesterName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ApprovedOn { get; set; }
        public DateTime? AppliedAt { get; set; }
        /// <summary>D365 status of an approved change: Pending / Sent / Failed (null before approval).</summary>
        public string? ErpStatus { get; set; }
        public string? ErpError { get; set; }
        public List<AssetChangeFieldDto> Changes { get; set; } = new();
        public AssetUpdateRequestDto Values { get; set; } = new();
    }

    /// <summary>An approval step waiting for the approver, with the asset change it is about.</summary>
    public class AssetPendingApprovalDto
    {
        /// <summary>Workflow step id: use it with the workflow approve / reject endpoints.</summary>
        public int StepId { get; set; }
        public int WorkflowInstanceId { get; set; }
        public int StepOrder { get; set; }
        public DateTime? DueAt { get; set; }
        public bool IsOverdue { get; set; }
        public bool IsDelegated { get; set; }
        public string? RequesterName { get; set; }
        public AssetChangeRequestDto? Request { get; set; }
    }

    public class AssetClassificationDto
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
    }
}

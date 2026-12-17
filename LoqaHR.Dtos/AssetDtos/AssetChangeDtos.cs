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
        /// <summary>true: only assets edited in LoqaHR and not in D365 yet.</summary>
        public bool? NeedsErpUpdate { get; set; }
        public RequestStatus? WorkflowStatus { get; set; }
    }

    /// <summary>
    /// Correction of an asset's values, saved directly on the asset (no approval) and sent to D365 by the outbox.
    /// AssetId identifies the asset and cannot be changed; AssetGroup, AssetType, AcquisitionDate and the dimensions
    /// are financial (D365 only) and are not part of the edit. A change of BranchCode starts the asset approval workflow again.
    /// </summary>
    public class AssetUpdateRequestDto
    {
        public string AssetId { get; set; } = "";
        public string AssetName { get; set; } = "";
        /// <summary>Branch (D365 code). Null = unchanged.</summary>
        public string? BranchCode { get; set; }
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
    }

    /// <summary>An approval step waiting for the approver, with the asset it is about (new asset / branch change).</summary>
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
        public DateTime? CreatedAt { get; set; }
        public AssetDto? Asset { get; set; }
    }

    /// <summary>A branch an asset can be in (D365 code).</summary>
    public class AssetBranchDto
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
    }

    public class AssetClassificationDto
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
    }
}

using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace LoqaHR.Access.Models.Assets
{
    public class AssetModel : BaseModel
    {
        [StringLength(25)]
        public string AssetId { get; set; }
        [StringLength(120)]
        public string AssetName { get; set; }
        [StringLength(120)]
        public string BranchCode { get; set; } = "";
        [StringLength(120)]
        public string Location { get; set; } = "";
        [StringLength(500)]
        public string Barcode { get; set; } = "";
        [StringLength(120)]
        public string RoomNumber { get; set; } = "";
        public long? Department { get; set; } = 0;
        public long? WorkerResponsible { get; set; } = 0;
        [StringLength(120)]
        public string SerialNum { get; set; } = "";
        [StringLength(20)]
        public string ModelYear { get; set; } = "";
        [StringLength(120)]
        public string Model { get; set; } = "";
        [StringLength(120)]
        public string Make { get; set; } = "";
        [StringLength(120)]
        public string WorkerName { get; set; } = "";
        [StringLength(120)]

        public string AssetType { get; set; } = "";
        [StringLength(25)]
        public string AssetGroup { get; set; } = "";
        public int? BranchSelfServicID { get; set; } = 0;

        [StringLength(120)]
        public string DepartmentCode { get; set; } = "";
        [StringLength(120)]
        public string BusinessUnitCode { get; set; } = "";
        public DateTime AcquisitionDate { get; set; } = DateTime.Now;

        public int? UserId { get; set; } = 0;

        // ---- kept in LoqaHR and pushed to D365 (AssetTable extension / MajorType)

        /// <summary>Employee code (AppUser.UniqueId / D365 personnel number) of the responsible employee.</summary>
        [StringLength(30)]
        public string? WorkerCode { get; set; }

        /// <summary>Classification = D365 AssetTable.MajorType (code).</summary>
        [StringLength(20)]
        public string? Classification { get; set; }

        [StringLength(120)]
        public string? ClassificationName { get; set; }

        public AssetPriority Priority { get; set; } = AssetPriority.None;

        public DateTime? ExpectedDeliveryDate { get; set; }

        /// <summary>
        /// RequestID of the last edit sent to D365 (stored in D365 too). A new number is taken on every edit,
        /// always higher than any number used before, so D365 can tell a new edit from a repeated push.
        /// </summary>
        public int? LastChangeRequestId { get; set; }

        // ---- direct edits (corrections of the current values) waiting to be sent to D365
        /// <summary>True after an edit in LoqaHR until the ERP outbox has sent the values to D365.</summary>
        public bool NeedsErpUpdate { get; set; }
        public DateTime? ValuesUpdatedAt { get; set; }
        public int? ValuesUpdatedBy { get; set; }
        /// <summary>When D365 last accepted the values of this asset.</summary>
        public DateTime? ErpUpdatedAt { get; set; }

        // ---- approval workflow "Assets": a new asset, and a change of the asset's branch
        public RequestStatus? WorkflowStatus { get; set; }
        public AssetWorkflowReason WorkflowReason { get; set; } = AssetWorkflowReason.None;
        /// <summary>The branch before the change that started the workflow (branch change only).</summary>
        [StringLength(120)]
        public string? PreviousBranchCode { get; set; }
        public int? WorkflowRequesterId { get; set; }
        public DateTime? WorkflowStartedAt { get; set; }
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedOn { get; set; }
    }

    /// <summary>Why the asset is (or was last) in the approval workflow.</summary>
    public enum AssetWorkflowReason
    {
        None = 0,
        NewAsset = 1,
        BranchChanged = 2
    }

    /// <summary>Same values as the D365 enum MZYAssetPriority.</summary>
    public enum AssetPriority
    {
        None = 0,
        Low = 1,
        Medium = 2,
        High = 3,
        Critical = 4
    }
}

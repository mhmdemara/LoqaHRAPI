using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using System;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.Assets
{
    /// <summary>
    /// A requested edit of an asset (workflow "AssetChangeRequests"). It holds the full set of
    /// editable values; on final approval they are copied to the asset and the asset is queued for D365.
    /// The asset number and the financial fields (group, type, acquisition date, dimensions) are not editable.
    /// </summary>
    public class AssetChangeRequestModel : BaseModel
    {
        public int AssetModelId { get; set; }
        public AssetModel? Asset { get; set; }

        [StringLength(25)]
        public string AssetId { get; set; } = "";

        [StringLength(120)]
        public string AssetName { get; set; } = "";
        [StringLength(120)]
        public string Location { get; set; } = "";
        [StringLength(120)]
        public string RoomNumber { get; set; } = "";
        [StringLength(500)]
        public string Barcode { get; set; } = "";
        [StringLength(120)]
        public string SerialNum { get; set; } = "";
        [StringLength(120)]
        public string Make { get; set; } = "";
        [StringLength(120)]
        public string Model { get; set; } = "";
        [StringLength(20)]
        public string ModelYear { get; set; } = "";
        [StringLength(30)]
        public string? WorkerCode { get; set; }
        [StringLength(20)]
        public string? Classification { get; set; }
        public AssetPriority Priority { get; set; } = AssetPriority.None;
        public DateTime? ExpectedDeliveryDate { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        /// <summary>
        /// Started automatically when the asset was created (D365 push or sync): the approvers review the new
        /// asset and its values; approving sends the LoqaHR fields to D365 like an edit.
        /// </summary>
        public bool IsNewAsset { get; set; }

        /// <summary>The asset values when the request was made (JSON), shown to the approver as "from → to".</summary>
        public string? OldValuesJson { get; set; }

        /// <summary>Requester.</summary>
        public int UserId { get; set; }

        public RequestStatus Status { get; set; } = RequestStatus.Pending;
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedOn { get; set; }

        /// <summary>When the approved values were copied to the asset.</summary>
        public DateTime? AppliedAt { get; set; }
    }
}

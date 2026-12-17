using System;
using System.Collections.Generic;
using System.Text;

namespace LoqaHR.Dtos.AssetDtos
{
    public class AssetDto
    {
        public int id { get; set; } = 0;
        public string AssetId { get; set; }

        public string AssetName { get; set; }
        public string BranchCode { get; set; } = "";
        public string Location { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string RoomNumber { get; set; } = "";
        public long? Department { get; set; } = 0;
        public long? WorkerResponsible { get; set; } = 0;
        public string SerialNum { get; set; } = "";
        public string ModelYear { get; set; } = "";
        public string Model { get; set; } = "";
        public string Make { get; set; } = "";
        public string WorkerName { get; set; } = "";

        public string AssetType { get; set; } = "";

        public string AssetGroup { get; set; } = "";
        public int? BranchSelfServicID { get; set; } = 0;
        public string DepartmentCode { get; set; } = "";

        public string BusinessUnitCode { get; set; } = "";
        public DateTime AcquisitionDate { get; set; }

        public int? UserId { get; set; } = null;

        // LoqaHR fields (also kept in D365); not read from the D365 asset push
        public string? WorkerCode { get; set; }
        public string? Classification { get; set; }
        public string? ClassificationName { get; set; }
        public LoqaHR.Access.Models.Assets.AssetPriority? Priority { get; set; }
        public DateTime? ExpectedDeliveryDate { get; set; }

        // ---- read only
        /// <summary>The values were edited in LoqaHR and are not in D365 yet.</summary>
        public bool NeedsErpUpdate { get; set; }
        public DateTime? ValuesUpdatedAt { get; set; }
        public string? ValuesUpdatedByName { get; set; }
        public DateTime? ErpUpdatedAt { get; set; }
        /// <summary>D365 send of the last edit: Pending / Sent / Failed / Skipped (null = never edited).</summary>
        public string? ErpStatus { get; set; }
        public string? ErpError { get; set; }
        /// <summary>Approval of the asset (new asset / branch change); null = never in the workflow.</summary>
        public LoqaHR.Access.Enum.RequestStatus? WorkflowStatus { get; set; }
        public LoqaHR.Access.Models.Assets.AssetWorkflowReason WorkflowReason { get; set; }
        public string? PreviousBranchCode { get; set; }
    }
}

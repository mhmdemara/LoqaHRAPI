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

        /// <summary>The last approved change request applied to this asset (also stored in D365, makes the push safe to repeat).</summary>
        public int? LastChangeRequestId { get; set; }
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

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
    }
}

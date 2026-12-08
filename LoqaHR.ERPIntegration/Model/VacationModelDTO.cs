using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace LoqaHR.ERPIntegration.Model
{
    public class VacationModelDTO
    {
        [JsonPropertyName("requestID")]
        public int RequestID { get; set; } = 0;

        [JsonPropertyName("requestDate")]
        public DateTime RequestDate { get; set; } = DateTime.Today;
        [JsonPropertyName("fromDate")]
        public DateTime FromDate { get; set; }
        [JsonPropertyName("toDate")]

        public DateTime ToDate { get; set; }
        [JsonPropertyName("workerCodeId")]

        public string WorkerCodeId { get; set; } = string.Empty;
        [JsonPropertyName("notes")]

        public string Notes { get; set; } = string.Empty;
        [JsonPropertyName("vacationTypeId")]

        public string VacationTypeId { get; set; } = string.Empty;

    }
    public class CreateVacationModelERPDTO : VacationModelDTO
    {
        [JsonPropertyName("companyCodeID")]
        public string CompanyCodeID { get; set; }
    }
}

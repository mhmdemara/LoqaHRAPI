using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace LoqaHR.ERPIntegration.Model
{
    public class BusinessTripDto
    {
        [JsonPropertyName("fromDate")]
        public DateTime FromDate { get; set; }
        [JsonPropertyName("toDate")]

        public DateTime ToDate { get; set; }
        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [JsonPropertyName("requestID")]
        public int RequestID { get; set; }

        [JsonPropertyName("businessTripPlace")]
        public string BusinessTripPlace { get; set; }

        [JsonPropertyName("note")]
        public string Note { get; set; }
    }

    public class CreateBusinessTripModelERPDTO : BusinessTripDto
    {
        [JsonPropertyName("companyCodeID")]
        public string CompanyCodeID { get; set; }
    }
}

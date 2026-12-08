using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace LoqaHR.ERPIntegration.Model
{
    public class ERPBankInstallationDto
    {
        [JsonPropertyName("transDate")]
        public DateTime TransDate { get; set; }

        [JsonPropertyName("toWhom")]
        public string ToWhom { get; set; }

        [JsonPropertyName("letterTypeId")]
        public int LetterTypeId { get; set; }

        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [JsonPropertyName("bankId")]
        public string BankId { get; set; }

        [JsonPropertyName("requestID")]
        public int RequestID { get; set; }
    }

    public class CreateBankInstallationERPDTO : ERPBankInstallationDto
    {
        [JsonPropertyName("companyCodeID")]
        public string CompanyCodeID { get; set; }
    }
}
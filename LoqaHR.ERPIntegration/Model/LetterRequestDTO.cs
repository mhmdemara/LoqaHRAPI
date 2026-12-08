using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace LoqaHR.ERPIntegration.Model
{
    public class ERPRequestDTO
    {
        public object RecData { get; set; }
    }

    public class CreateLetterRequestDTO
    {
        [JsonPropertyName("transDate")]
        public DateTime TransDate { get; set; }

        [JsonPropertyName("letterTypeId")]
        public int LetterTypeId { get; set; }

        [JsonPropertyName("toWhom")]
        public string ToWhom { get; set; }

        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [JsonPropertyName("withSalary")]
        public int WithSalary { get; set; }
        [JsonPropertyName("requestID")]
        public int RequestID { get; set; }
    }
    public class CreateLetterRequestWithCompanyDTO : CreateLetterRequestDTO
    {
        [JsonPropertyName("companyCodeID")]
        public string CompanyCodeID { get; set; }
    }

    }
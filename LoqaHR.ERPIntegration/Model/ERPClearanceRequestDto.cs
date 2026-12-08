using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace LoqaHR.ERPIntegration.Model
{
    public class ERPClearanceRequestDto
    {
        //

        //public DateTime RequestedLastWorkingDate { get; set; }
        [JsonPropertyName("transDate")]
        public DateTime TransDate { get; set; }
        [JsonPropertyName("userId")]
        public int UserId { get; set; }
        [JsonPropertyName("eosRequestCodeId")]
        public string EosRequestCodeId { get; set; }
        [JsonPropertyName("selfServiceID")]
        public int SelfServiceID { get; set; }

        
        
    }
    public class ERPClearanceRequestERPDto : ERPClearanceRequestDto
    {
        public string CompanyCodeID { get; set; }
    }
    }

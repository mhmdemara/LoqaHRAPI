using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models
{
    public class SettingsModel : BaseModel
    {
        //Basic Settings

        [StringLength(20)]
        public string Country { get; set; }

        [StringLength(4)]
        public string PhoneCountryCode { get; set; }

        [StringLength(15)]
        public string Currency { get; set; }

        [MaxLength(4)]
        public string CurrencySymbol { get; set; }

        [MaxLength(3)]
        public string DistanceUnit { get; set; }

        [MaxLength(100)]
        public string? CenterLatitude { get; set; }

        [MaxLength(100)]
        public string? CenterLongitude { get; set; }

        [MinLength(1), MaxLength(100)]
        public int MapZoomLevel { get; set; } = 0;

    }
}

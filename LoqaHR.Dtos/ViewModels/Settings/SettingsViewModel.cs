using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.ViewModels.Settings
{
    public class SettingsViewModel
    {
        //Basic

        public string Country { get; set; }

        public string PhoneCountryCode { get; set; }

        public string Currency { get; set; }

        public string CurrencySymbol { get; set; }

        public string DistanceUnit { get; set; }

        [MaxLength(100)]
        public string? CenterLatitude { get; set; }

        [MaxLength(100)]
        public string? CenterLongitude { get; set; }

        public int MapZoomLevel { get; set; }

    }
}

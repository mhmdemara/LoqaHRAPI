using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models
{
    public class SASettingsModel : NoTenantBaseModel
    {
        //Basic Settings
        [StringLength(120)]
        public string AppName { get; set; }
        [StringLength(20)]
        public string AppVersion { get; set; }

        [StringLength(20)]
        public string Country { get; set; }

        [StringLength(4)]
        public string PhoneCountryCode { get; set; }

        [StringLength(15)]
        public string Currency { get; set; }

        [MaxLength(4)]
        public string CurrencySymbol { get; set; }


        //Mobile App Settings
        [StringLength(20)]
        public string MAppVersion { get; set; }

        [MaxLength(10)]
        public string MLocationUpdateIntervalType { get; set; }

        public int MLocationUpdateInterval { get; set; }

        [MaxLength(100)]
        public string MPrivacyPolicyLink { get; set; }

        [MaxLength(200)]
        public string ApiBaseUrl { get; set; }


        //SMS settings
        public bool TwilioStatus { get; set; }

        [MaxLength(200)]
        public string TwilioAccountSid { get; set; }

        [MaxLength(400)]
        public string TwilioAuthToken { get; set; }

        [MaxLength(30)]
        public string TwilioFromNumber { get; set; }

        //Dashboard Settings
        [MaxLength(10)]
        public string OfflineCheckTimeType { get; set; }

        public int OfflineCheckTime { get; set; }

        //Paypal Settings

        [MaxLength(500)]
        public string? PaypalClientId { get; set; }

        [MaxLength(500)]
        public string? PaypalClientSecret { get; set; }

        public PaypalModeEnum? PaypalMode { get; set; }

        [MaxLength(1000)]
        public string LeaveDocumentPath { get; set; }

        [MaxLength(1000)]
        public string PaySlipPath { get; set; }

        [MaxLength(1000)]
        public string ExpenseDocumentPath { get; set; }

    }

    public enum PaypalModeEnum
    {
        Sandbox,
        Live
    }
}

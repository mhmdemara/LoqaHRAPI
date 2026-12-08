using LoqaHR.Core.SharedModels;
using LoqaHR.Access.Models;

namespace LoqaHR.Core.SASettings;

public interface ISASettings
{
    Task AddSettings(SASettingsVM settings, int userId);

    Task<bool> UpdateTwilioSettings(string sid, string authToken, string fromNumber, int? userId = null);

    Task<bool> UpdateTwilioStatus(bool status, int? userId = null);

    Task<bool> UpdateBasicSettings(string appName, string appVersion, string country, string phoneCountryCode, string currency, string currencySymbol, int? userId = null);

    /*Task<bool> UpdateFireBaseSettings(string fCMServerKey, string fCMSenderId, int? userId = null);*/

    Task<bool> UpdateDashboardSettings(string offlineCheckTimeType, string offlineCheckTime, int? userId = null);

    Task<bool> UpdateMobileAppSettings(string appVersion, string mLocationUpdateIntervalType, string mLocationUpdateInterval, string mPrivacyPolicyLink, string ApiBaseUrl, int? userId = null);

    Task<bool> UpdatePaypalSettings(string paypalClientId, string paypalClientSecret, PaypalModeEnum paypalMode, int? userId = null);

    Task<string> GetOfflineCheckType();

    Task<string> GetCurrencySymbol();

    Task<string> GetCurrency();

    Task<string> GetAppVersion();

    Task<string> GetAppName();

    Task<string> GetApiBaseUrl();

    Task<int> GetOfflineCheckTime();

   /* Task<SASettingsVM> GetAll();
    Task<BasicSettingsVM> GetBasicSettings();
    Task<DashboardSettingsVM> GetDashboardSettings();
    Task<MobileAppSettingsVM> GetMobileAppSettings();
    Task<PaypalSettingsVM> GetPaypalSettings();*/
}

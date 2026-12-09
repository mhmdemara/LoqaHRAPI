using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Settings;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Settings
{
    public class SettingsService : ISettings
    {
        private readonly AppDbContext _context;

        public SettingsService(AppDbContext context)
        {
            _context = context;
        }
        public async Task<ResponseDTO> GetAppSettingsAsync()
        {
            try
            {
                var adminSettings = await _context.SASettings.AsNoTracking().FirstOrDefaultAsync();

                var settings = await _context.AppSettings.AsNoTracking().FirstOrDefaultAsync();

                string updateType = "s";

                if (adminSettings != null && string.IsNullOrEmpty(adminSettings.MLocationUpdateIntervalType))
                {
                    if (adminSettings.MLocationUpdateIntervalType.ToLower() == "minutes")
                    {
                        updateType = "m";
                    }
                }

                SettingResult result = new SettingResult()
                {
                    CurrencySymbol = settings == null || string.IsNullOrEmpty(settings.CurrencySymbol) ? "" : settings.CurrencySymbol,
                    Currency = settings == null || string.IsNullOrEmpty(settings.Currency) ? "" : settings.Currency,
                    DistanceUnit = settings == null || string.IsNullOrEmpty(settings.DistanceUnit) ? "" : settings.DistanceUnit,
                    CountryPhoneCode = settings == null || string.IsNullOrEmpty(settings.PhoneCountryCode) ? "" : settings.PhoneCountryCode,
                    MobileAppVersion = settings == null || string.IsNullOrEmpty(adminSettings.MAppVersion) ? "2.0.0" : adminSettings.MAppVersion,
                    //Admin Settings
                    AppVersion = adminSettings == null || string.IsNullOrEmpty(adminSettings.AppVersion) ? "V1.0" : adminSettings.AppVersion,
                    PrivacyPolicyUrl = adminSettings == null || string.IsNullOrEmpty(adminSettings.MPrivacyPolicyLink) ? "" : adminSettings.MPrivacyPolicyLink,
                    LocationUpdateInterval = adminSettings == null || adminSettings.MLocationUpdateInterval == 0 ? 30 : adminSettings.MLocationUpdateInterval,
                    LocationUpdateIntervalType = updateType,
                    LogoURL = settings?._company?.LogURL == null ? "CompanyProfile/DefualtLogo.jpg" : settings._company?.LogURL
                };

                return new ResponseDTO
                {
                    IsSuccess = true,
                    Data = result
                };
            }
            catch (Exception)
            {
                return new ResponseDTO
                {
                    Message = "Unable to get the settings"
                };
            }
        }

        public async Task<ResponseDTO> GetAzureConfigAsync(string userEmail)
        {
            try
            {
                string hostName = "";
                if (!string.IsNullOrEmpty(userEmail) && userEmail.Contains("@"))
                {
                    hostName = userEmail.Split('@')[1];
                }
                else
                {
                    return ResponseDTO.Error("Can not found valid Email Address");
                }
                var adminSettings = await _context.AzureConfiguration
                    .Where(a => a.TenantDomain == hostName)
                    .AsNoTracking()
                    .FirstOrDefaultAsync();
                var _result = new
                {
                    AzureInstance = adminSettings.AzureInstance,
                    AzureDomain = adminSettings.AzureDomain,
                    AzureTenantId = adminSettings.AzureTenantId,
                    ClientId = adminSettings.ClientId,
                    // ClientSecret is never sent: this endpoint is anonymous and no client needs it
                    CallbackPath = adminSettings.CallbackPath,
                    MobileCallbackPath = adminSettings.MobileCallbackPath,
                };

                return ResponseDTO.Succeeded(_data: _result);
            }
            catch (Exception)
            {
                return ResponseDTO.Error("Unable to get the settings");
            }
        }
        public async Task<ResponseDTO> GetApplicationSettingsAsync()
        {
            try
            {
                var adminSettings = await _context.SASettings.AsNoTracking().FirstOrDefaultAsync();

                var settings = await _context.ApplicationSettings.AsNoTracking().ToListAsync();

                string updateType = "s";

                if (adminSettings != null && string.IsNullOrEmpty(adminSettings.MLocationUpdateIntervalType))
                {
                    if (adminSettings.MLocationUpdateIntervalType.ToLower() == "minutes")
                    {
                        updateType = "m";
                    }
                }
                SettingResult result = new SettingResult()
                {
                    CurrencySymbol = settings.FirstOrDefault(s => s.Key == "CurrencySymbol")?.Value,
                    Currency = settings.FirstOrDefault(s => s.Key == "Currency")?.Value,
                    DistanceUnit = settings.FirstOrDefault(s => s.Key == "DistanceUnit")?.Value,
                    CountryPhoneCode = settings.FirstOrDefault(s => s.Key == "PhoneCountryCode")?.Value,

                    //Admin Settings
                    AppVersion = string.IsNullOrEmpty(adminSettings.AppVersion) ? "V1.0" : adminSettings.AppVersion,
                    PrivacyPolicyUrl = string.IsNullOrEmpty(adminSettings.MPrivacyPolicyLink) ? "" : adminSettings.MPrivacyPolicyLink,
                    LocationUpdateInterval = adminSettings.MLocationUpdateInterval == 0 ? 30 : adminSettings.MLocationUpdateInterval,
                    LocationUpdateIntervalType = updateType
                };

                return new ResponseDTO
                {
                    IsSuccess = true,
                    Data = result
                };
            }
            catch (Exception)
            {
                return new ResponseDTO
                {
                    Message = "Unable to get the settings"
                };
            }
        }

    }
}

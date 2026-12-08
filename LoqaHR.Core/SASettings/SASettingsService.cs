
using LoqaHR.Core.SASettings;
using LoqaHR.Core.SharedModels;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ESSWebPortal.Core.SuperAdmin;

public class SASettingsService : ISASettings
{
    private readonly AppDbContext _context;
    //private readonly IMapper _mapper;

    public SASettingsService(AppDbContext context)//,// IMapper mapper)
    {
        _context = context;
        // _mapper = mapper;
    }

    public async Task AddSettings(SASettingsVM newRec, int userId)
    {
        SettingsModel setting = new();// _mapper.Map<SASettingsVM, SettingsModel>(settings);


        setting.Country = newRec.Country;
        setting.PhoneCountryCode = newRec.PhoneCountryCode;
        setting.Currency = newRec.Currency;
        setting.CurrencySymbol = newRec.CurrencySymbol;
        /* setting.MAppVersion = newRec.MAppVersion;
         setting.MLocationUpdateIntervalType = newRec.MLocationUpdateIntervalType;
         setting.MLocationUpdateInterval = newRec.MLocationUpdateInterval;
         setting.MPrivacyPolicyLink = newRec.MPrivacyPolicyLink;
         setting.ApiBaseUrl = newRec.ApiBaseUrl;
         setting.PaypalClientId = newRec.PaypalClientId;
         setting.PaypalClientSecret = newRec.PaypalClientSecret;
         setting.PaypalMode = newRec.PaypalMode;
         setting.TwilioIsEnabled = newRec.TwilioIsEnabled;
         setting.TwilioAccountSid = newRec.TwilioAccountSid;
         setting.TwilioAuthToken = newRec.TwilioAuthToken;
         setting.TwilioFromNumber = newRec.TwilioFromNumber;
         setting.OfflineCheckTimeType = newRec.OfflineCheckTimeType;
         setting.OfflineCheckTime = newRec.OfflineCheckTime; 
         setting.AppName = newRec.AppName;
         setting.AppVersion = newRec.AppVersion;*/


        setting.CreatedAt = DateTime.Now;
        setting.UpdatedBy = userId;

        await _context.AppSettings.AddAsync(setting);
        await _context.SaveChangesAsync();
    }


    public async Task<string> GetOfflineCheckType()
    {
        var data = await _context.SASettings
            .Select(x => x.OfflineCheckTimeType)
            .FirstOrDefaultAsync();

        if (data == null || string.IsNullOrEmpty(data)) return "m";

        return data.ToLower().Equals("minutes") ? "m" : "s";

    }

    public async Task<int> GetOfflineCheckTime()
    {
        var data = await _context.SASettings
            .Select(x => x.OfflineCheckTime)
            .FirstOrDefaultAsync();

        if (data == 0) return 30;

        return data;
    }

    public async Task<SASettingsVM> GetAll()
    {
        SASettingsVM vm = new SASettingsVM();

        var settings = await _context.SASettings
            .AsNoTracking()
            .FirstOrDefaultAsync();
        //Basic
        vm.AppName = settings.AppName;
        vm.Country = settings.Country;
        vm.PhoneCountryCode = settings.PhoneCountryCode;
        vm.AppVersion = settings.AppVersion;
        vm.Currency = settings.Currency;
        vm.CurrencySymbol = settings.CurrencySymbol;

        //Mobile
        vm.MAppVersion = settings.MAppVersion;
        vm.MPrivacyPolicyLink = settings.MPrivacyPolicyLink;
        vm.MLocationUpdateInterval = settings.MLocationUpdateInterval;
        vm.MLocationUpdateIntervalType = settings.MLocationUpdateIntervalType;
        vm.ApiBaseUrl = settings.ApiBaseUrl;

        //PayPal
        vm.PaypalClientId = settings.PaypalClientId;
        vm.PaypalClientSecret = settings.PaypalClientSecret;
        vm.PaypalMode = settings.PaypalMode;

        //Twilio
        vm.TwilioIsEnabled = settings.TwilioStatus;
        vm.TwilioFromNumber = settings.TwilioFromNumber;
        vm.TwilioAccountSid = settings.TwilioAccountSid;
        vm.TwilioAuthToken = settings.TwilioAuthToken;

        //Dashboard
        vm.OfflineCheckTime = settings.OfflineCheckTime;
        vm.OfflineCheckTimeType = settings.OfflineCheckTimeType;



        return vm;
    }

    public async Task<bool> UpdateSettings(SASettingsVM newRec, int userId)
    {
        try
        {
            SettingsModel setting = new();// _mapper.Map<SASettingsVM, SettingsModel>(settings);

            setting.Country = newRec.Country;
            setting.PhoneCountryCode = newRec.PhoneCountryCode;
            setting.Currency = newRec.Currency;
            setting.CurrencySymbol = newRec.CurrencySymbol;

            setting.CreatedAt =  DateTime.Now;
            setting.UpdatedBy = userId;

            await _context.AppSettings.AddAsync(setting);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task<bool> UpdateTwilioSettings(string sid, string authToken, string fromNumber, int? userId = null)
    {
        if (string.IsNullOrWhiteSpace(sid) || string.IsNullOrEmpty(authToken) || string.IsNullOrEmpty(fromNumber)) { return false; }
        try
        {
            var settings = await _context.SASettings.FirstOrDefaultAsync();
            settings.TwilioAccountSid = sid;
            settings.TwilioAuthToken = authToken;
            settings.TwilioFromNumber = fromNumber;
            settings.UpdatedAt = DateTime.Now;
            settings.UpdatedBy = userId;

            _context.SASettings.Update(settings);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task<bool> UpdateTwilioStatus(bool status, int? userId = null)
    {
        try
        {
            var settings = await _context.SASettings.FirstOrDefaultAsync();
            settings.TwilioStatus = status;
            settings.UpdatedAt = DateTime.Now;
            settings.UpdatedBy = userId;

            _context.SASettings.Update(settings);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task<bool> UpdateBasicSettings(string appName, string appVersion, string country, string phoneCountryCode, string currency, string currencySymbol, int? userId = null)
    {
        if (string.IsNullOrEmpty(appName) || string.IsNullOrEmpty(appVersion) ||
            string.IsNullOrEmpty(country) || string.IsNullOrEmpty(phoneCountryCode) ||
            string.IsNullOrEmpty(currency) || string.IsNullOrEmpty(currencySymbol)) { return false; }

        try
        {
            var settings = await _context.SASettings.FirstOrDefaultAsync();

            settings.AppName = appName;
            settings.AppVersion = appVersion;
            settings.Country = country;
            settings.PhoneCountryCode = phoneCountryCode;
            settings.Currency = currency;
            settings.CurrencySymbol = currencySymbol;
            settings.UpdatedAt = DateTime.Now;
            settings.UpdatedBy = userId;

            _context.Update(settings);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /*public async Task<bool> UpdateFireBaseSettings(string fCMServerKey, string fCMSenderId, int? userId = null)
    {
        if (string.IsNullOrEmpty(fCMServerKey) || string.IsNullOrEmpty(fCMSenderId)) { return false; }

        try
        {
            var settings = await _context.AppSettings.FirstOrDefaultAsync();

            settings.FCMServerKey = fCMServerKey;
            settings.FCMSenderId = fCMSenderId;
            settings.UpdatedAt = DateTime.Now;
            settings.UpdatedBy = userId;

            _context.AppSettings.Update(settings);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }*/

    public async Task<bool> UpdateDashboardSettings(string offlineCheckTimeType, string offlineCheckTime, int? userId = null)
    {
        if (string.IsNullOrEmpty(offlineCheckTimeType) || string.IsNullOrEmpty(offlineCheckTime)) { return false; }

        try
        {
            var settings = await _context.SASettings.FirstOrDefaultAsync();

            settings.OfflineCheckTimeType = offlineCheckTimeType;
            settings.OfflineCheckTime = Convert.ToInt32(offlineCheckTime);
            settings.UpdatedAt = DateTime.Now;
            settings.UpdatedBy = userId;

            _context.SASettings.Update(settings);
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception) { return false; }
    }

    public async Task<bool> UpdateMobileAppSettings(string appVersion, string mLocationUpdateIntervalType, string mLocationUpdateInterval, string mPrivacyPolicyLink, string ApiBaseUrl, int? userId = null)
    {
        if (string.IsNullOrEmpty(appVersion) || string.IsNullOrEmpty(mPrivacyPolicyLink) || string.IsNullOrEmpty(ApiBaseUrl)) { return false; }

        try
        {
            var settings = await _context.SASettings.FirstOrDefaultAsync();

            settings.MLocationUpdateInterval = Convert.ToInt32(mLocationUpdateInterval);
            settings.MLocationUpdateIntervalType = mLocationUpdateIntervalType;
            settings.MPrivacyPolicyLink = mPrivacyPolicyLink;
            settings.MAppVersion = appVersion;
            settings.ApiBaseUrl = ApiBaseUrl;
            settings.UpdatedAt = DateTime.Now;
            settings.UpdatedBy = userId;

            _context.SASettings.Update(settings);
            await _context.SaveChangesAsync();

            return true;

        }
        catch (Exception) { return false; }
    }

    public async Task<bool> UpdatePaypalSettings(string paypalClientId, string paypalClientSecret, PaypalModeEnum paypalMode, int? userId = null)
    {
        if (string.IsNullOrEmpty(paypalClientId) || string.IsNullOrEmpty(paypalClientSecret)) { return false; }

        try
        {
            var settings = await _context.SASettings.FirstOrDefaultAsync();

            settings.PaypalClientId = paypalClientId;
            settings.PaypalClientSecret = paypalClientSecret;
            settings.PaypalMode = paypalMode;
            settings.UpdatedAt = DateTime.Now;
            settings.UpdatedBy = userId;

            _context.SASettings.Update(settings);
            await _context.SaveChangesAsync();

            return true;

        }
        catch (Exception) { return false; }
    }

    public async Task<string> GetCurrencySymbol()
    {
        var currency = await _context.SASettings
             .Select(x => x.CurrencySymbol)
             .FirstOrDefaultAsync();

        if (string.IsNullOrEmpty(currency)) return "$";

        return currency;
    }
    public async Task<string> GetCurrency()
    {
        var currency = await _context.SASettings
             .Select(x => x.Currency)
             .FirstOrDefaultAsync();

        if (string.IsNullOrEmpty(currency)) return "USD";

        return currency;
    }

    public async Task<string> GetAppVersion()
    {
        var appVersion = await _context.SASettings
            .Select(x => x.AppVersion)
            .FirstOrDefaultAsync();

        if (string.IsNullOrEmpty(appVersion)) return "1.0";

        return appVersion;
    }

    public async Task<string> GetAppName()
    {
        var appName = await _context.SASettings
            .Select(x => x.AppName)
            .FirstOrDefaultAsync();

        if (string.IsNullOrEmpty(appName)) return "Field Manager";

        return appName;
    }

    public async Task<string> GetApiBaseUrl()
    {
        var data = await _context.SASettings
           .Select(x => x.ApiBaseUrl)
           .FirstOrDefaultAsync();

        if (string.IsNullOrEmpty(data)) return "";

        return data;
    }
    /*
    public async Task<PaypalSettingsVM> GetPaypalSettings()
    {
        var paypalSettings = await _context.SASettings
            .Select(x => new PaypalSettingsVM
            {
                PaypalMode = x.PaypalMode,
                PaypalClientId = x.PaypalClientId,
                PaypalClientSecret = x.PaypalClientSecret
            }).FirstOrDefaultAsync();
        return paypalSettings;
    }

    public async Task<BasicSettingsVM> GetBasicSettings()
    {
        BasicSettingsVM vm = new();

        var settings = await _context.SASettings
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (settings is not null)
        {
            vm.AppName = settings.AppName;
            vm.Country = settings.Country;
            vm.PhoneCountryCode = settings.PhoneCountryCode;
            vm.AppVersion = settings.AppVersion;
            vm.Currency = settings.Currency;
            vm.CurrencySymbol = settings.CurrencySymbol;
        }

        return vm;
    }

    public async Task<SMSSettingsVM> GetSMSSettings()
    {
        SMSSettingsVM vm = new();

        return vm;
    }

    public async Task<DashboardSettingsVM> GetDashboardSettings()
    {
        DashboardSettingsVM vm = new();

        var settings = await _context.SASettings
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (settings is not null)
        {
            vm.OfflineCheckTime = settings.OfflineCheckTime;
            vm.OfflineCheckTimeType = settings.OfflineCheckTimeType;
        }

        return vm;
    }

    public async Task<MobileAppSettingsVM> GetMobileAppSettings()
    {
        MobileAppSettingsVM vm = new();

        var settings = await _context.SASettings
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (settings is not null)
        {
            vm.MAppVersion = settings.MAppVersion;
            vm.MLocationUpdateInterval = settings.MLocationUpdateInterval;
            vm.ApiBaseUrl = settings.ApiBaseUrl;
            vm.MLocationUpdateIntervalType = settings.MLocationUpdateIntervalType;
            vm.MPrivacyPolicyLink = settings.MPrivacyPolicyLink;
        }

        return vm;
    }

    */
}

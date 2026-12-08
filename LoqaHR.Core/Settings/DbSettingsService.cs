
using LoqaHR.Core.SharedModels;
using LoqaHR.Core.SharedModels.Settings;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Core.Settings
{
    public class DbSettingsService : IDbSettings
    {
        private readonly AppDbContext _context;
        //private readonly IMapper _mapper;

        public DbSettingsService(AppDbContext context)//,IMapper mapper)
        {
            _context = context;
            //_mapper = mapper;
        }


        public async Task<bool> UpdateMapSettings(string lat, string lng, int zoomLevel, int? userId = null)
        {
            try
            {
                var settings = await _context.AppSettings.FirstOrDefaultAsync();
                if (settings == null)
                {
                    throw new Exception("settings not added");
                }
                settings.CenterLatitude = lat;
                settings.CenterLongitude = lng;
                settings.MapZoomLevel = zoomLevel;
                settings.UpdatedAt = DateTime.Now;
                _context.Update(settings);
                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task<string> GetPhoneNumberCode()
        {
            var phoneCode = await _context.AppSettings
                .Select(x => x.PhoneCountryCode)
                .FirstOrDefaultAsync();

            if (string.IsNullOrEmpty(phoneCode)) return "+91";

            return phoneCode;
        }

        public async Task<MapSettingsDto> GetMapSettings()
        {
            var settings = await _context.AppSettings
                 .Select(x => new MapSettingsDto
                 {
                     Latitude = x.CenterLatitude,
                     Longitude = x.CenterLongitude,
                     MapZoomLevel = x.MapZoomLevel
                 }).FirstOrDefaultAsync();

            return settings;
        }

        public async Task AddSettings(SettingsDto newRec, int userId)
        {
            //var setting = _mapper.Map<SettingsDto, SettingsModel>(settings);
            SettingsModel setting = new();// _mapper.Map<SASettingsVM, SettingsModel>(settings);

            setting.Country = newRec.Country;
            setting.PhoneCountryCode = newRec.PhoneCountryCode;
            setting.Currency = newRec.Currency;
            setting.CurrencySymbol = newRec.CurrencySymbol;

            setting.CreatedAt = DateTime.Now;
            setting.UpdatedBy = userId;

            setting.CreatedAt =  DateTime.Now;
            setting.UpdatedBy =  userId;

            await _context.AppSettings.AddAsync(setting);
            await _context.SaveChangesAsync();
        }



        public async Task<SettingsDto> GetAll()
        {
            SettingsDto vm = new SettingsDto();

            var settings = await _context.AppSettings
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (settings is not null)
            {
                vm.PhoneCountryCode = settings.PhoneCountryCode;
                vm.Currency = settings.Currency;
                vm.CurrencySymbol = settings.CurrencySymbol;
                vm.DistanceUnit = settings.DistanceUnit;
                vm.CenterLongitude = settings.CenterLongitude;
                vm.CenterLatitude = settings.CenterLatitude;
                vm.MapZoomLevel = settings.MapZoomLevel;
            }

            vm.Country = settings.Country;

            return vm;
        }

        public async Task<bool> UpdateSettings(SettingsDto newRec, int userId)
        {
            try
            {
                //var setting = _mapper.Map<SettingsDto, SettingsModel>(settings);
                SettingsModel setting = new();// _mapper.Map<SASettingsVM, SettingsModel>(settings);

                setting.Country = newRec.Country;
                setting.PhoneCountryCode = newRec.PhoneCountryCode;
                setting.Currency = newRec.Currency;
                setting.CurrencySymbol = newRec.CurrencySymbol;

                setting.CreatedAt = DateTime.Now;
                setting.UpdatedBy = userId;

                setting.CreatedAt = DateTime.Now;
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


        public async Task<bool> UpdateBasicSettings(string country, string phoneCountryCode, string currency, string currencySymbol, string distanceUnit, int? userId = null)
        {
            if (string.IsNullOrEmpty(country) || string.IsNullOrEmpty(phoneCountryCode) ||
                string.IsNullOrEmpty(currency) || string.IsNullOrEmpty(currencySymbol) ||
                string.IsNullOrEmpty(distanceUnit)) { return false; }

            try
            {
                var settings = await _context.AppSettings.FirstOrDefaultAsync();

                settings.Country = country;
                settings.PhoneCountryCode = phoneCountryCode;
                settings.Currency = currency;
                settings.CurrencySymbol = currencySymbol;
                settings.DistanceUnit = distanceUnit;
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


        public async Task<string> GetCurrencySymbol()
        {
            var currency = await _context.AppSettings
                 .Select(x => x.CurrencySymbol)
                 .FirstOrDefaultAsync();

            if (string.IsNullOrEmpty(currency)) return "$";

            return currency;
        }


        public async Task<string> GetApiBaseUrl()
        {
            var data = await _context.SASettings
               .Select(x => x.ApiBaseUrl)
               .FirstOrDefaultAsync();

            if (string.IsNullOrEmpty(data)) return "";

            return data;
        }
    }
}

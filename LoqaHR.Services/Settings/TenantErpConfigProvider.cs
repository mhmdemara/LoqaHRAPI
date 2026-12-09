using LoqaHR.ERPBasicCofig.Interfaces;
using LoqaHR.ERPBasicCofig.Model;
using K = LoqaHR.Services.Settings.TenantSettingsCatalog.Keys;

namespace LoqaHR.Services.Settings
{
    /// <summary>The ERP (Dynamics 365) connection from the settings of the current company.</summary>
    public class TenantErpConfigProvider : IERPConfigProvider
    {
        private readonly ITenantSettings _settings;

        public TenantErpConfigProvider(ITenantSettings settings) => _settings = settings;

        public APIAuthenticateContract Get()
        {
            var s = _settings.Current;
            return new APIAuthenticateContract
            {
                BaseURL = s.String(K.ErpBaseUrl),
                SubURL = s.String(K.ErpSubUrl),
                DataAreaId = s.String(K.ErpDataAreaId),
                ApplicationId = s.String(K.ErpApplicationId),
                ClientSecret = s.String(K.ErpClientSecret),
                Authority = s.String(K.ErpAuthority),
            };
        }
    }
}

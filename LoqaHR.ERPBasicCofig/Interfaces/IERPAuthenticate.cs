using Microsoft.IdentityModel.Clients.ActiveDirectory;

namespace LoqaHR.ERPBasicCofig.Interfaces
{
    public interface IERPAuthenticate
    {
        Task<AuthenticationResult> AccessTokenGenerator();
        Task<HttpResponseMessage> ERPRequest(HttpMethod httpMethod, string _SrvsURL, string body = null);

        /// <summary>Asks Azure AD for a token with the company's ERP settings: (true, null) or (false, the reason).</summary>
        Task<(bool Ok, string? Error)> TestConnectionAsync();
    }
}

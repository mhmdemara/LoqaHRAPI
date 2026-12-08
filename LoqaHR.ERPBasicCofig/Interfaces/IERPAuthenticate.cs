using Microsoft.IdentityModel.Clients.ActiveDirectory;

namespace LoqaHR.ERPBasicCofig.Interfaces
{
    public interface IERPAuthenticate
    {
        Task<AuthenticationResult> AccessTokenGenerator();
        Task<HttpResponseMessage> ERPRequest(HttpMethod httpMethod, string _SrvsURL, string body = null);
    }
}

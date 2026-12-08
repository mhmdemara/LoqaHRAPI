using LoqaHR.ERPBasicCofig.Interfaces;
using LoqaHR.ERPBasicCofig.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Clients.ActiveDirectory;
using System.Text;

namespace LoqaHR.ERPBasicCofig.Services
{
    public class ERPAuthenticate : IERPAuthenticate
    {
        public const string OAuthHeader = "Authorization";
        private readonly IConfiguration _configuration;
        string bearerkey;
        public APIAuthenticateContract authContract { get; set; }
        public string BearerKey
        {
            get { return bearerkey; }
        }
        public ERPAuthenticate(IConfiguration configuration)
        {

            _configuration = configuration;
            authContract = new APIAuthenticateContract();

            var ConfigValue = _configuration.GetSection("ERPEndPointConfig").Get<APIAuthenticateContract>();
            authContract.BaseURL = ConfigValue.BaseURL;// _configuration["SysData:baseURL"];// "https://axuat.chi.gov.sa/";
            authContract.SubURL = ConfigValue.SubURL;//_configuration["SysData:subURL"];
            authContract.ApplicationId = ConfigValue.ApplicationId;//_configuration["SysData:applicationId"]; //"d06545d9-e190-47ac-bda0-43e20ba8ec0a";
            authContract.ClientSecret = ConfigValue.ClientSecret;//_configuration["SysData:clientSecret"]; //"myT_WII2VL_n6ZcuS8aRvxp8yYdh5B5lrVy492ot";
            authContract.Authority = ConfigValue.Authority;//_configuration["SysData:authority"]; //"https://devadfs.chi.gov.sa/adfs/";
        }
        public async Task<AuthenticationResult> AccessTokenGenerator()
        {
            AuthenticationResult resulttxt = null;
            try
            {
                ClientCredential credentials = new ClientCredential(authContract.ApplicationId, authContract.ClientSecret);
                var authContext = new AuthenticationContext(authContract.Authority, false);
                resulttxt = await authContext.AcquireTokenAsync(resource: authContract.BaseURL, credentials);
                return resulttxt;
            }
            catch (Exception ex)
            {
                if (ex.InnerException != null)
                {
                    //resulttxt = "Authentication failed: " + ex.InnerException.Message;
                }
                else
                {
                    // resulttxt = "Authentication failed: " + ex.Message;
                }
            }
            return resulttxt;
        }

        public async Task<HttpResponseMessage> ERPRequest(HttpMethod httpMethod, string _SrvsURL, string body = null)
        {
            var accessToken = await AccessTokenGenerator();
            if (accessToken != null)
            {
                Console.WriteLine(accessToken.AccessToken);
                if (accessToken != null)
                {
                    var client = new HttpClient();
                    string requestUri = GetSRVSURI(_SrvsURL);
                    var msg = new HttpRequestMessage(httpMethod, requestUri);
                    msg.Headers.Add("OData-MaxVersion", "4.0");
                    msg.Headers.Add("OData-Version", "4.0");
                    msg.Headers.Add("Prefer", "odata.include-annotations=\"*\"");

                    // Passing AccessToken in Authentication header  
                    msg.Headers.Add("Authorization", $"Bearer {accessToken.AccessToken}");

                    if (body != null)
                        msg.Content = new StringContent(body, UnicodeEncoding.UTF8, "application/json");

                    return await client.SendAsync(msg);
                }
            }
            return null;
        }

        public string GetSRVSURI(string _SRVSPath)
        {
            string _SRVSURI = authContract.BaseURL.TrimEnd('/') + "/" + authContract.SubURL.TrimEnd('/') + "/" + _SRVSPath.ToString(); //_BaseURL.TrimEnd('/') + "/namespaces/AXSF/api/services/" + _SRVSPath;
            return _SRVSURI;
        }



    }
}

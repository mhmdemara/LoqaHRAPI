using LoqaHR.ERPBasicCofig.Interfaces;
using LoqaHR.ERPBasicCofig.Model;
using Microsoft.IdentityModel.Clients.ActiveDirectory;
using System.Text;

namespace LoqaHR.ERPBasicCofig.Services
{
    public class ERPAuthenticate : IERPAuthenticate
    {
        public const string OAuthHeader = "Authorization";
        private readonly IERPConfigProvider _config;
        private APIAuthenticateContract? _contract;
        string bearerkey;

        /// <summary>The ERP connection of the current company (read from its settings on first use).</summary>
        public APIAuthenticateContract authContract
        {
            get => _contract ??= _config.Get() ?? new APIAuthenticateContract();
            set => _contract = value;
        }
        public string BearerKey
        {
            get { return bearerkey; }
        }
        public ERPAuthenticate(IERPConfigProvider config)
        {
            _config = config;
        }
        public async Task<(bool Ok, string? Error)> TestConnectionAsync()
        {
            var c = authContract;
            var missing = new List<string>();
            if (string.IsNullOrWhiteSpace(c.BaseURL)) missing.Add("Base URL");
            if (string.IsNullOrWhiteSpace(c.Authority)) missing.Add("Authority");
            if (string.IsNullOrWhiteSpace(c.ApplicationId)) missing.Add("Application ID");
            if (string.IsNullOrWhiteSpace(c.ClientSecret)) missing.Add("Client secret");
            if (missing.Count > 0) return (false, "Missing: " + string.Join(", ", missing));
            try
            {
                var credentials = new ClientCredential(c.ApplicationId, c.ClientSecret);
                var authContext = new AuthenticationContext(c.Authority, false);
                var token = await authContext.AcquireTokenAsync(resource: c.BaseURL, credentials);
                return token != null && !string.IsNullOrEmpty(token.AccessToken) ? (true, null) : (false, "No token returned");
            }
            catch (Exception ex)
            {
                var msg = (ex.InnerException ?? ex).Message;
                return (false, msg.Length > 400 ? msg[..400] : msg);
            }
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

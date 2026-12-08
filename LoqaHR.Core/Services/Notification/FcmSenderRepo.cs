using Azure.Core;
using CorePush.Google;
using CorePush.Interfaces;
using CorePush.Utils;
using Google.Apis.Auth.OAuth2;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;
using System.Text;
using static System.Net.WebRequestMethods;

namespace LoqaHR.Core.Services.Notification
{
    public class FcmSenderRepo : IFcmSender
    {
        private const string fcmUrl = "https://fcm.googleapis.com/v1/projects/meenass/messages:send";//"https://fcm.googleapis.com/fcm/send";

        private readonly FcmSettings settings;

        //private readonly HttpClient http;

        public FcmSenderRepo(FcmSettings settings)//, HttpClient http)
        {
            this.settings = settings ?? throw new ArgumentNullException("settings");
            //this.http = http ?? throw new ArgumentNullException("http");
        }

        public Task<FcmResponse> SendAsync(string deviceId, object payload, CancellationToken cancellationToken = default(CancellationToken))
        {
            JObject jObject = JObject.FromObject(payload);
            jObject.Remove("to");
            jObject.Add("to", JToken.FromObject(deviceId));
            return SendAsync(jObject, cancellationToken);
        }

        [Obsolete]
        private async Task<string> GetToken()
        {
            var credential = GoogleCredential
        .FromFile("FCMServiceAccount.json")
        .CreateScoped("https://www.googleapis.com/auth/firebase.messaging");

            var accessToken = await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
            return accessToken;
        }

        public async Task<FcmResponse> SendAsync(object payload, CancellationToken cancellationToken = default(CancellationToken))
        {
            string content = JsonHelper.Serialize(payload);

            FcmResponse _res = new FcmResponse();
            List<FcmResult> Results = new List<FcmResult>();

            var _token = await this.GetToken();

            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Post,
                "https://fcm.googleapis.com/v1/projects/meenass/messages:send");

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
            request.Content = new StringContent(content, Encoding.UTF8, "application/json");

            var response = await client.SendAsync(request);

            string text = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                //throw new HttpRequestException("Firebase notification error: " + text);
                FcmResult newrow = new FcmResult();
                newrow.Error = text;
                Results.Add(newrow);
                _res.Results = Results;
                return _res;
            }
            
            return JsonHelper.Deserialize<FcmResponse>(text);
        }
    }
}

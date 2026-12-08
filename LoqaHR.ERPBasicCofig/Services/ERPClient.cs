using LoqaHR.ERPBasicCofig.Interfaces;
using LoqaHR.ERPBasicCofig.Model;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace LoqaHR.ERPBasicCofig.Services
{
    public class ERPClient : IERPClient
    {
        private readonly IERPAuthenticate authenticate;

        private readonly ILogger _loger;
        public ERPClient(IERPAuthenticate _authenticate , ILogger loger)
        {
            authenticate = _authenticate;
            _loger = loger;
        }

        public async Task<ERPResponseDTO> GetOperation(string _SrvsURL, string body = null)
        {
            HttpResponseMessage message = await authenticate.ERPRequest(httpMethod: HttpMethod.Get, _SrvsURL, body);
            var jsonResult = await ReadResponse(message);
            return jsonResult;
        }
        public async Task<ERPResponseDTO> PostOperation(string _SrvsURL, string body)
        {
            HttpResponseMessage message = await authenticate.ERPRequest(httpMethod: HttpMethod.Post, _SrvsURL: _SrvsURL, body: body);
            var jsonResult = await ReadResponse(message);
            return jsonResult;
        }

        private async Task<ERPResponseDTO> ReadResponse(HttpResponseMessage response)
        {
            string _errorMsg = "";
            try
            {
                if (response == null)
                    return ERPResponseDTO.Error("Null Response");

                string jsonResult = await response.Content.ReadAsStringAsync();

                _loger.LogWarning($"HTTP Status: {(int)response.StatusCode} Response: {jsonResult}");
                // HTTP request itself failed
                if (!response.IsSuccessStatusCode)
                {
                     _errorMsg = string.IsNullOrWhiteSpace(jsonResult) ? $"HTTP Error: {(int)response.StatusCode} - {response.ReasonPhrase}" : jsonResult;
                    _loger.LogWarning($"Error: {_errorMsg}");
                    return ERPResponseDTO.Error(_errorMsg);
                }

                // Empty response
                if (string.IsNullOrWhiteSpace(jsonResult))
                {
                    _errorMsg = "Empty response from ERP";

                    _loger.LogWarning(_errorMsg);
                    return ERPResponseDTO.Error(_errorMsg);
                }
                MZYIHISResponseDTO erpResponse = new MZYIHISResponseDTO();
                try
                {
                     erpResponse = JsonConvert.DeserializeObject<MZYIHISResponseDTO>(jsonResult);
                }
                catch (Exception ex)
                {
                    _errorMsg =  $"Invalid ERP JSON response: {ex.Message}. Response: {jsonResult}";
                    _loger.LogWarning(_errorMsg);
                    return ERPResponseDTO.Error(_errorMsg);
                }
                // Business-level failure
                if (!erpResponse.IsSuccess)
                {
                    return ERPResponseDTO.Error(string.IsNullOrWhiteSpace(erpResponse.resultdescription)
                            ? jsonResult : erpResponse.resultdescription);
                }

                // Business-level success
                return ERPResponseDTO.Success(jsonResult);
            }
            catch (Exception ex)
            {
                _errorMsg = $"Exception: {ex.Message} Response: {ex.InnerException?.StackTrace}";
                _loger.LogError(_errorMsg);
                return ERPResponseDTO.Error(ex.Message);
            }
        }
        public class MZYIHISResponseDTO
        {
            public bool IsSuccess { get; set; }

            public string interfacetype { get; set; }

            public string resultcode { get; set; }

            public string resultdescription { get; set; }

            public string transactionid { get; set; }
        }
        private async Task<ERPResponseDTO> ReadResponse02(HttpResponseMessage _request)
        {
            string jsonResult;
            try
            {
                if (_request == null)
                    return ERPResponseDTO.Error("Null Response");
                using (HttpContent _res = (HttpContent)_request.Content)
                {
                    using (Stream stream = await _res.ReadAsStreamAsync())
                    {
                        using (StreamReader reader = new StreamReader(stream))
                        {
                            jsonResult = reader.ReadToEnd();
                        }
                    }
                }
                Console.WriteLine(jsonResult);
                if (jsonResult == null || jsonResult.ToLower().Contains("error") || jsonResult.ToLower().Contains("exception") || jsonResult.ToLower().Contains("failed"))
                {
                    return ERPResponseDTO.Error(jsonResult);
                }
                return ERPResponseDTO.Success(jsonResult);
            }
            catch (Exception ex)
            {
                return ERPResponseDTO.Error(ex.Message);
            }
        }
    }
}

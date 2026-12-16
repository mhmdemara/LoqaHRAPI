using LoqaHR.ERPBasicCofig.Interfaces;
using LoqaHR.ERPBasicCofig.Model;
using LoqaHR.ERPIntegration.Interfaces;
using LoqaHR.ERPIntegration.Model;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LoqaHR.ERPIntegration.Services
{
    public class ERPSrvs : IERPSrvs
    {

        private readonly IERPClient api_Client;
        private readonly IERPConfigProvider _config;
        private APIAuthenticateContract? _configValues;

        /// <summary>The ERP connection of the current company (its DataAreaId goes with every request).</summary>
        private APIAuthenticateContract ConfigValues => _configValues ??= _config.Get() ?? new APIAuthenticateContract();

        public ERPSrvs(IERPClient _apiClient, IERPConfigProvider config)
        {
            api_Client = _apiClient;
            _config = config;
        }
        public async Task<ERPResponseDTO> CreateUserOrders(List<CreateLetterRequestDTO> request)
        {
            try
            {
                ERPRequestDTO letterRequestDTO = new ERPRequestDTO();
                var _newReq = request.Select(l => new CreateLetterRequestWithCompanyDTO
                {
                    CompanyCodeID = ConfigValues.DataAreaId,
                    LetterTypeId = l.LetterTypeId,
                    RequestID = l.RequestID,
                    ToWhom = l.ToWhom,
                    TransDate = l.TransDate,
                    UserId = l.UserId,
                    WithSalary = l.WithSalary
                });
                letterRequestDTO.RecData = _newReq;
                string _data = JsonSerializer.Serialize(letterRequestDTO);
                var _result = await api_Client.PostOperation(ERPURLModel.CreateLetterRequest, _data);
                _result.PayLoad = _data;
                return _result;
            }
            catch (Exception ex)
            {
                string Serializedata = JsonSerializer.Serialize(request);
                string _msg = $"Error {ex.Message} - {ex.StackTrace} - Payload {Serializedata}";
                return ERPResponseDTO.Error(_msg);
            }
        }

        public async Task<ERPResponseDTO> CreateBankInstallation(List<ERPBankInstallationDto> request)
        {
            try
            {
                ERPRequestDTO letterRequestDTO = new ERPRequestDTO();
                var _newReq = request.Select(l => new CreateBankInstallationERPDTO
                {
                    BankId = l.BankId,
                    LetterTypeId = l.LetterTypeId,
                    ToWhom = l.ToWhom,
                    TransDate = l.TransDate,
                    UserId = l.UserId,
                    RequestID = l.RequestID,
                    CompanyCodeID = ConfigValues.DataAreaId
                });
                letterRequestDTO.RecData = _newReq;
                string _data = JsonSerializer.Serialize(letterRequestDTO);
                var _result = await api_Client.PostOperation(ERPURLModel.CreateBankInstallation, _data);
                _result.PayLoad = _data;
                return _result;
            }
            catch (Exception ex)
            {
                string Serializedata = JsonSerializer.Serialize(request);
                string _msg = $"Error {ex.Message} - {ex.StackTrace} - Payload {Serializedata}";
                return ERPResponseDTO.Error(_msg);
            }
        }
        public async Task<ERPResponseDTO> CreateLeaves(List<VacationModelDTO> request)
        {
            try
            {
                ERPRequestDTO letterRequestDTO = new ERPRequestDTO();
                var _newReq = request.Select(l => new CreateVacationModelERPDTO
                {
                    CompanyCodeID = ConfigValues.DataAreaId,
                    VacationTypeId = l.VacationTypeId,
                    RequestID = l.RequestID,
                    RequestDate = l.RequestDate,
                    FromDate = l.FromDate,
                    ToDate = l.ToDate,
                    WorkerCodeId = l.WorkerCodeId,
                    Notes = l.Notes
                });
                letterRequestDTO.RecData = _newReq;
                string _data = JsonSerializer.Serialize(letterRequestDTO);
                var _result = await api_Client.PostOperation(ERPURLModel.CreateVacation, _data);
                _result.PayLoad = _data;
                return _result;
            }
            catch (Exception ex)
            {
                string Serializedata = JsonSerializer.Serialize(request);
                string _msg = $"Error {ex.Message} - {ex.StackTrace} - Payload {Serializedata}";
                return ERPResponseDTO.Error(_msg);
            }
        }

        public async Task<ERPResponseDTO> CreateBusinessTrip(List<BusinessTripDto> request)
        {
            try
            {
                ERPRequestDTO letterRequestDTO = new ERPRequestDTO();
                var _newReq = request.Select(l => new CreateBusinessTripModelERPDTO
                {
                    CompanyCodeID = ConfigValues.DataAreaId,
                    RequestID = l.RequestID,
                    FromDate = l.FromDate,
                    ToDate = l.ToDate,
                    BusinessTripPlace = l.BusinessTripPlace,
                    UserId = l.UserId,
                    Note = l.Note
                });
                letterRequestDTO.RecData = _newReq;
                string _data = JsonSerializer.Serialize(letterRequestDTO);
                var _result = await api_Client.PostOperation(ERPURLModel.CreateBusinessTrip, _data);
                _result.PayLoad = _data;
                return _result;
            }
            catch (Exception ex)
            {
                string Serializedata = JsonSerializer.Serialize(request);
                string _msg = $"Error {ex.Message} - {ex.StackTrace} - Payload {Serializedata}";
                return ERPResponseDTO.Error(_msg);
            }
        }

        public async Task<ERPResponseDTO> CreateClearanceRequest(List<ERPClearanceRequestDto> request)
        {
            try
            {
                ERPRequestDTO letterRequestDTO = new ERPRequestDTO();
                var _newReq = request.Select(l => new ERPClearanceRequestERPDto
                {
                    CompanyCodeID = ConfigValues.DataAreaId,
                    EosRequestCodeId = l.EosRequestCodeId,
                    TransDate = l.TransDate,
                    SelfServiceID = l.SelfServiceID,
                    UserId = l.UserId
                });
                letterRequestDTO.RecData = _newReq;
                string _data = JsonSerializer.Serialize(letterRequestDTO);
                var _result = await api_Client.PostOperation(ERPURLModel.CreateClearanceRequest, _data);
                _result.PayLoad = _data;
                return _result;
            }
            catch (Exception ex)
            {
                string Serializedata = JsonSerializer.Serialize(request);
                string _msg = $"Error {ex.Message} - {ex.StackTrace} - Payload {Serializedata}";
                return ERPResponseDTO.Error(_msg);
            }
        }

        public async Task<ERPResponseDTO> CreateSalaryReport(List<SalaryReportDto> request)
        {
            try
            {
                ERPRequestDTO letterRequestDTO = new ERPRequestDTO();
                var _newReq = request.Select(l => new SalaryReportERPDto
                {
                    RequestID = l.RequestID,
                    SalaryCodeID = l.SalaryCodeID,
                    WorkerCodeID = l.WorkerCodeID,
                    CompanyCodeID = ConfigValues.DataAreaId
                });
                letterRequestDTO.RecData = _newReq;
                string _data = JsonSerializer.Serialize(letterRequestDTO);
                var _result = await api_Client.PostOperation(ERPURLModel.CreateSalaryLetterRequest, _data);
                _result.PayLoad = _data;
                return _result;
            }
            catch (Exception ex)
            {
                string Serializedata = JsonSerializer.Serialize(request);
                string _msg = $"Error {ex.Message} - {ex.StackTrace} - Payload {Serializedata}";
                return ERPResponseDTO.Error(_msg);
            }
        }
        public async Task<ERPResponseDTO> GetAttendanceHistory(string _CompanyName)
        {
            try
            {
                var data = new
                {
                    _CompanyName = _CompanyName
                };

                string _data = JsonSerializer.Serialize(data);
                var _result = await api_Client.PostOperation(ERPURLModel.GetAttendanceHistory, _data);
                return _result;
            }
            catch (Exception ex)
            {
                string _msg = $"Error {ex.Message} - {ex.StackTrace}";
                return ERPResponseDTO.Error(_msg);
            }
        }

        public async Task<ERPPayrollTransactionResult> CreatePayrollTransaction(ERPPayrollTransactionRequest request)
        {
            string payload = "";
            try
            {
                // Property names are the D365 data member names; "_request" is the X++ parameter name.
                var body = new
                {
                    _request = new
                    {
                        Company = string.IsNullOrWhiteSpace(ConfigValues.DataAreaId) ? null : ConfigValues.DataAreaId,
                        request.ExternalReference,
                        request.TransactionType,
                        TransDate = request.TransDate.ToString("yyyy-MM-dd'T'00:00:00"),
                        request.Month,
                        request.Year,
                        request.Notes,
                        request.Activate,
                        Lines = request.Lines.Select(l => new { l.WorkerCode, l.Amount, l.Notes, l.Memo }),
                    }
                };
                payload = JsonSerializer.Serialize(body, new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull });
                var response = await api_Client.PostOperation(ERPURLModel.CreatePayrollTransaction, payload);

                // Success and business failures both carry the D365 response JSON in Message; transport errors carry text.
                var parsed = TryParsePayrollResult(response.Message);
                if (parsed != null) return parsed;
                return new ERPPayrollTransactionResult { IsSuccess = false, Message = response.Message };
            }
            catch (Exception ex)
            {
                return new ERPPayrollTransactionResult { IsSuccess = false, Message = $"Error {ex.Message} - Payload {payload}" };
            }
        }

        public string CompanyCode => ConfigValues.DataAreaId ?? "";

        private static readonly JsonSerializerOptions RecordJson = new() { DefaultIgnoreCondition = JsonIgnoreCondition.Never };

        public async Task<ErpOperationResult> PostRecords(string operation, string parameterName, IEnumerable<object> records)
        {
            string payload = "";
            try
            {
                var body = new Dictionary<string, object> { [parameterName] = records.ToList() };
                payload = JsonSerializer.Serialize(body, RecordJson);
                var response = await api_Client.PostOperation(operation, payload);
                var result = ErpResponseParser.Parse(response.IsPassed, response.Message);
                result.Payload = payload;
                return result;
            }
            catch (Exception ex)
            {
                return new ErpOperationResult { IsSuccess = false, IsTransportError = true, Message = $"Error {ex.Message}", Payload = payload };
            }
        }

        public async Task<ErpOperationResult> GetAssetsInfo(string afterAssetId, int pageSize)
        {
            var payload = JsonSerializer.Serialize(new { _companyId = CompanyCode, _afterAssetId = afterAssetId ?? "", _pageSize = pageSize });
            return await PostRaw(ERPURLModel.GetAssetsInfo, payload);
        }

        public async Task<ErpOperationResult> GetAssetMajorTypes()
        {
            var payload = JsonSerializer.Serialize(new { _companyId = CompanyCode });
            return await PostRaw(ERPURLModel.GetAssetMajorTypes, payload);
        }

        private async Task<ErpOperationResult> PostRaw(string operation, string payload)
        {
            try
            {
                var response = await api_Client.PostOperation(operation, payload);
                var result = ErpResponseParser.Parse(response.IsPassed, response.Message);
                result.Payload = payload;
                return result;
            }
            catch (Exception ex)
            {
                return new ErpOperationResult { IsSuccess = false, IsTransportError = true, Message = $"Error {ex.Message}", Payload = payload };
            }
        }

        private static ERPPayrollTransactionResult? TryParsePayrollResult(string? json)
        {
            if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{")) return null;
            try
            {
                var result = JsonSerializer.Deserialize<ERPPayrollTransactionResult>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (result == null) return null;
                result.Errors ??= new List<string>();
                return result;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public async Task<ERPResponseDTO> GetWorkerDimensionData(string _CompanyName)
        {
            try
            {
                var data = new
                {
                    _CompanyName = _CompanyName
                };

                string _data = JsonSerializer.Serialize(data);
                var _result = await api_Client.PostOperation(ERPURLModel.GetWorkerDimensionData, _data);
                return _result;
            }
            catch (Exception ex)
            {
                string _msg = $"Error {ex.Message} - {ex.StackTrace}";
                return ERPResponseDTO.Error(_msg);
            }
        }
    }
}


using LoqaHR.ERPBasicCofig.Model;
using LoqaHR.ERPIntegration.Model;

namespace LoqaHR.ERPIntegration.Interfaces
{
    public interface IERPSrvs
    {
        Task<ERPResponseDTO> CreateUserOrders(List<CreateLetterRequestDTO> request);

        Task<ERPResponseDTO> CreateLeaves(List<VacationModelDTO> request);

        Task<ERPResponseDTO> CreateBankInstallation(List<ERPBankInstallationDto> request);
        Task<ERPResponseDTO> CreateBusinessTrip(List<BusinessTripDto> request);
        Task<ERPResponseDTO> CreateClearanceRequest(List<ERPClearanceRequestDto> request);

        Task<ERPResponseDTO> CreateSalaryReport(List<SalaryReportDto> request);

        Task<ERPResponseDTO> GetWorkerDimensionData(string _CompanyName);

        Task<ERPResponseDTO> GetAttendanceHistory(string _CompanyName);

        /// <summary>Creates one payroll transaction document (header + lines) in D365. Never throws.</summary>
        Task<ERPPayrollTransactionResult> CreatePayrollTransaction(ERPPayrollTransactionRequest request);

        /// <summary>D365 company (DataAreaId) of the current LoqaHR company.</summary>
        string CompanyCode { get; }

        /// <summary>
        /// Calls a D365 operation that takes a list of records (List RecData / List _request).
        /// The records are serialized as they are: use the exact D365 DataMember names. Never throws.
        /// </summary>
        Task<ErpOperationResult> PostRecords(string operation, string parameterName, IEnumerable<object> records);

        /// <summary>Assets of the company after <paramref name="afterAssetId"/> (ordered by AssetId). Never throws.</summary>
        Task<ErpOperationResult> GetAssetsInfo(string afterAssetId, int pageSize);

        /// <summary>D365 asset major types (the asset classifications). Never throws.</summary>
        Task<ErpOperationResult> GetAssetMajorTypes();
    }
}

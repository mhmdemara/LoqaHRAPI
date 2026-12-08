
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
    }
}

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Salaries;
using LoqaHR.Dtos.SalaryCertificate;

namespace LoqaHR.Services.Salaries
{
    public interface ISalaries
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> GetSalaryList(int userId);

        Task<ResponseDTO> GetSalaryDetails(int userId, string SalaryCodeId);
        Task<ResponseDTO> GetByID(int id);
        Task<ResponseDTO> CreateNew(int userId, CreateSalaryDto request);

        Task<ResponseDTO> PrintSalaryReport(SalaryReportDto request);

        Task<ResponseDTO> GetSalaryReport();
        Task<ResponseDTO> UpdateRequest(int userId, UpdateSalaryDto request);


        Task<ResponseDTO> DeleteRequest(int requestId);

    }
}

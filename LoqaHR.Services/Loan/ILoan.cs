using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Loan;

namespace LoqaHR.Services.Loan
{
    public interface ILoan
    {
        Task<ResponseDTO> GetLoanTypes();

        Task<ResponseDTO> GetLoanRequests(int userId);

        Task<ResponseDTO> CreateLoanRequest(int userId, CreateLoanRequest request);

        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> DeleteRequest(int requestId);

    }
}

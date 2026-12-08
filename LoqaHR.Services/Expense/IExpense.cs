using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Expense;

namespace LoqaHR.Services.Expense
{
    public interface IExpense
    {
        Task<ResponseDTO> GetExpenseTypes();

        Task<ResponseDTO> GetExpenseRequests(int userId);

        Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0);
        Task<ResponseDTO> CreateExpenseRequest(int userId, CreateExpenseRequest request);

        Task<ResponseDTO> DeleteExpenseRequest(int id);

        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> UpdateDocument(int requestId, string fileName);
    }
}

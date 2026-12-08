using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Client;

namespace LoqaHR.Services.Customers
{
    public interface ICustomerService
    {
        Task<ResponseDTO> GetReceipts();

        Task<ResponseDTO> GetReceiptsForWorker(int userId);

        Task<ResponseDTO> GetReceiptsByID(int Id);

        Task<ResponseDTO> CreateReceipts(int userId, CreateCustomerReceipts request);

        Task<ResponseDTO> UpdateReceipts(int userId, UpdateCustomerReceipts request);

        Task<ResponseDTO> DeleteRequest(int requestId);

        Task<ResponseDTO> GetMethodOfPayment();
        
    }
}

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.ViewModels;
using Microsoft.AspNetCore.Http;

namespace LoqaHR.Services.Leave
{
    public interface ILeave
    {
        Task<ResponseDTO> GetLeaveTypes();

        Task<ResponseDTO> GetLeaveRequests(int userId, LeaveFilter _serch, DateTime? _fromDate = null );

        Task<ResponseDTO> CancelLeaveDays(int requestId);
        Task<ResponseDTO> GetActiveRequests(int userId);
        Task<ResponseDTO> GetVacationBalance(LeaveFilter _serch);
        Task<ResponseDTO> GetActiveLeaveERP();
       Task<ResponseDTO> CreateLeaveAdjustment(int userId, LeaveTrackerDto _dto);
        Task<ResponseDTO> GetLeaveRequestById(int RequestID);

        Task<ResponseDTO> UpdateLeaveWorkingDays(DateTime? _startDate);
        Task<ResponseDTO> CreateLeaveRequest(CreateLeaveRequestWithFile request);
        Task<int?> GetLastRequestId(int userId);

        Task<ResponseDTO> UpdateDocument(int requestId, string documentUrl);

        Task<ResponseDTO> DeleteRequest(int requestId);

        Task<string> UploadDocuments(IFormFile file);

    }
}

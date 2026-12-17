using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;
using LoqaHR.Dtos.ViewModels;

namespace LoqaHR.Services.Attendance
{
    public interface IAttendanceValidator
    {
        //Task<ResponseDTO> GetEmployeeShift(int employeeId, DateTime from, DateTime to);

        Task<ResponseDTO> ResolveInOut(List<TrackingModel> logs, ScheduleModel shift);
        Task<ResponseDTO> ApplyAttendanceRuleEngine(TimeSheet sheet, ScheduleModel shift);

        Task<ResponseDTO> _allTrans(AttendanceFilter serch = null, int UserID = 0);
        Task<ResponseDTO> CheckStatus(string DeviceId = "");
        /// <summary>One row per employee for one day (status, check-in / out); with ManagerId his team.</summary>
        Task<List<LoqaHR.Dtos.Attendance.AttendanceToExcelDto>> GetAttendanceDailyData(LoqaHR.Dtos.ViewModels.AttendanceReportFilter? data = null);

        Task<ResponseDTO> AttendanceDailyManagerReport();

        /// <summary>The daily team attendance e-mail to every manager; returns the e-mails sent.</summary>
        Task<int> SendManagerDailyEmailsAsync(DateTime reportDate, bool directOnly);

        /// <summary>The valid e-mails of the HR daily report setting.</summary>
        Task<List<string>> HrRecipientsAsync();
        Task<ResponseDTO> GetAllAttendanceTracker(AttendanceFilter serch = null, int UserID = 0);
        Task<ResponseDTO> AttendanceDailyReport(AttendanceReportFilter? data = null);

        Task<ResponseDTO> DailyReport(AttendanceReportFilter? data = null);

        Task<ResponseDTO> AbsenceNotification();
        Task<ResponseDTO> GetCurrentLocationName(UserCurrenLocation serch , int UserID = 0);
        Task<byte[]> ExportAttendance();
    }
}

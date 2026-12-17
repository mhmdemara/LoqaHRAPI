using ClosedXML.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;
using LoqaHR.Dtos.Device;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Services.EmailSender;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Ocsp;
using System.IO;
using System.Net.Mail;


//using System.Device.Location;

namespace LoqaHR.Services.Attendance
{
    public class AttendanceValidator : IAttendanceValidator
    {
        private readonly AppDbContext _context;
        protected readonly IHttpContextAccessor httpContext;
        private readonly IAppEmailSender emailSender;
        public AttendanceValidator(AppDbContext context, IHttpContextAccessor _httpContext, IAppEmailSender _emailSender)
        {
            _context = context;
            httpContext = _httpContext;
            emailSender = _emailSender;
        }

        public async Task<ResponseDTO> CheckStatus(string DeviceId = "")
        {
            try
            {
                var userId = httpContext.HttpContext.GetUserId();

                StatusUpdateResult result = new StatusUpdateResult();

                var _user = await _context.Users.Include(d => d.UserDevice).Include(i => i.Schedules)
                    .ThenInclude(i => i.ScheduleLines)
                    .Where(x => x.Id == userId)
                    .FirstOrDefaultAsync();

                //AppLogHelper.CreateLogStatic("CheckDeviceId", $"DeviceId {DeviceId} - userId {userId}");
                if (!string.IsNullOrWhiteSpace(DeviceId) && _user?.UserDevice?.DeviceId.ToLower() != "unknown" && DeviceId.ToLower() != "unknown" && _user?.UserDevice?.DeviceId != DeviceId)
                {
                    AppLogHelper.CreateLogStatic("CheckDeviceId", $"DeviceId {DeviceId} - userId {userId} - result {result.Status}");
                    //return ResponseDTO.Error($"Unknown Device Id!!");
                }

                var userStaus = _user?.Status;

                result.UserStatus = userStaus.ToString().ToLower();

                var attendance = await _context.Attendances
                    .Include(x => x.Employee).OrderByDescending(x => x.CreatedAt)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.EmployeeId == userId && x.CreatedAt.Date == DateTime.Now.Date);

                result.Status = "new";
                var firstSchedule = _user?.Schedule;
                if (attendance != null)
                {
                    if (attendance.Status == AttendanceStatus.CheckedIn)
                    {
                        result.Status = "checkedin";
                        result.CheckInAt = attendance.CheckInTime.ToString("hh:mm tt");
                    }
                    else
                    {
                        result.Status = "checkedout";
                        result.CheckInAt = attendance.CheckInTime.ToString("hh:mm tt");
                        result.CheckOutAt = attendance.CheckOutTime != null ? attendance.CheckOutTime.Value.ToString("hh:mm tt") : "";
                    }
                }
                else
                {
                    var firstLineSchedule = firstSchedule?.FirstLine;
                    attendance = await _context.Attendances
                   .Include(x => x.Employee).OrderByDescending(x => x.CreatedAt)
                   .AsNoTracking()
                   .FirstOrDefaultAsync(x => x.EmployeeId == userId && x.CreatedAt.Date == DateTime.Now.AddDays(-1).Date);

                    if (attendance != null && attendance.Status == AttendanceStatus.CheckedIn && firstLineSchedule != null && firstSchedule.IsNightShift == true)
                    {
                        result.Status = "checkedin";
                        result.CheckInAt = attendance.CheckInTime.ToString("hh:mm tt");
                    }
                }

                if (result.Status == "checkedout" && firstSchedule != null && firstSchedule.MultiAttend == true)
                    result.Status = "new";



                var _result = ResponseDTO.Succeeded("Done", result);
                return _result;
            }
            catch (Exception ex)
            {
                // AppLogHelper.CreateLogStatic("CheckStatus", $"Message {ex.Message} - StackTrace {ex.StackTrace} - InnerException {ex.InnerException?.Message}");
                return ResponseDTO.Error($"Error {ex.Message}");
            }

        }

        public async Task<ResponseDTO> _allTrans(AttendanceFilter serch = null, int UserID = 0)
        {
            try
            {
                DateTime _dateNow = DateTime.Now;

                int Month = serch?.Month ?? _dateNow.Month;
                int Year = serch?.Year ?? _dateNow.Year;
                int Day = serch?.Day ?? _dateNow.Day;

                var targetDate = new DateTime(Year, Month, Day);


                var query = _context.Attendances.Include(e => e.Employee).AsQueryable();

                if (UserID > 0)
                    query = query.Where(l => l.EmployeeId == UserID);

                if (serch?.ManagerId is int managerId && managerId != 0)
                {
                    if (serch.DirectOnly)
                        query = query.Where(l => l.Employee.ParentId == managerId);
                    else
                    {
                        // the whole team: direct reports and everyone under them, to the last level
                        var team = await LoqaHR.Services.Employee.OrgHierarchy.SubordinateIdsAsync(_context, managerId);
                        query = query.Where(l => team.Contains(l.EmployeeId));
                    }
                }

                if (Month > 0 && Year > 0)
                {
                    query = query.Where(l => l.CheckInTime.Year == Year && l.CheckInTime.Month == Month);
                }
                if (serch != null && serch.Day != null && serch.Day > 0)
                    query = query.Where(l => l.CheckInTime.Day == Day);

                var searchProperty = serch?.search + serch?.SearchProperty ?? "";//.ToLower();

                if (!string.IsNullOrEmpty(searchProperty))
                {
                    query = query.Where(l => l.Employee != null &&
                       (l.Employee.UniqueId != null && l.Employee.UniqueId.ToLower().Contains(searchProperty))
                    || (l.Employee.FirstName != null && l.Employee.FirstName.ToLower().Contains(searchProperty))
                    || (l.Employee.LastName != null && l.Employee.LastName.ToLower().Contains(searchProperty))
                    || (l.Employee.PhoneNumber != null && l.Employee.PhoneNumber.ToLower().Contains(searchProperty))
                    || (l.Employee.Email != null && l.Employee.Email.ToLower().Contains(searchProperty))).AsQueryable();
                }


                query = ApplySorting(query, serch);
                var total = await query.CountAsync();

                if (serch.PageSize > 0 && serch.PageIndex > 0)
                {
                    query = query.Skip((serch.PageIndex - 1) * serch.PageSize).Take(serch.PageSize);
                }

                var _allTrans = await query.Select(x => new AttendanceDto
                {
                    Id = x.Id,
                    WorkerName = x.Employee.EmplyeeName,
                    WorkerCodeID = x.Employee.UniqueId,
                    ManagerName = x.Employee.Parent != null ? (x.Employee.Parent.FirstName + " " + x.Employee.Parent.LastName).Trim() : null,
                    Date = x.CreatedAt.Date.ToString("dd/MM/yyyy"),
                    CheckInTime = x.CheckInTime.ToString("hh:mm tt"),
                    CheckOutTime = x.CheckOutTime.HasValue ? x.CheckOutTime.Value.ToString("hh:mm tt") : string.Empty,
                    WorkingHours = x.WorkingHours.ToString(@"hh\:mm"),
                    Status = x.Status.ToString(),
                    ApprovedOn = x.ApprovedOn.HasValue ? x.ApprovedOn.Value.ToString("dd/MM/yyyy hh:mm tt") : string.Empty,
                }).ToListAsync();
                // Get total count before pagination


                return ResponseDTO.SuccessPaginatedRes(_allTrans, total, serch.PageIndex, serch.PageSize);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Error {ex.Message} - {ex.InnerException?.Message}");
            }
        }

        public async Task<ResponseDTO> GetAllAttendanceTracker(AttendanceFilter serch = null, int UserID = 0)
        {
            try
            {
                DateTime _dateNow = DateTime.Now;

                int Month = serch?.Month ?? _dateNow.Month;
                int Year = serch?.Year ?? _dateNow.Year;
                int Day = serch?.Day ?? _dateNow.Day;

                var targetDate = new DateTime(Year, Month, Day);
                var searchProperty = serch?.SearchProperty?.ToLower() ?? "";

                var query = _context.Trackings.Include(e => e.Attendance).Include(e => e.Employee).AsQueryable();

                if (UserID > 0)
                    query = query.Where(l => l.Attendance.EmployeeId == UserID);



                if (Month > 0 && Year > 0)
                {

                    query = query.Where(l =>
                        l.CreatedAt.Year == Year &&
                        l.CreatedAt.Month == Month);
                }
                //if (serch != null && serch.Day != null && serch.Day > 0)
                // query = query.Where(l => l.CreatedAt.Day == targetDate.Day);

                if (serch != null && !string.IsNullOrEmpty(searchProperty))
                {
                    query = query.Where(l => l.Employee != null &&
                    ((l.Employee.FirstName != null && l.Employee.FirstName.ToLower().Contains(searchProperty))
                    || (l.Employee.LastName != null && l.Employee.LastName.ToLower().Contains(searchProperty))
                    || (l.Employee.UniqueId != null && l.Employee.UniqueId.ToLower().Contains(searchProperty))
                    || (l.Employee.PhoneNumber != null && l.Employee.PhoneNumber.ToLower().Contains(searchProperty))
                    || (l.Employee.Email != null && l.Employee.Email.ToLower().Contains(searchProperty))
                    ));
                }

                // query = ApplySorting(query, serch);
                var total = await query.CountAsync();

                if (serch.PageSize > 0 && serch.PageIndex > 0)
                {
                    query = query.Skip((serch.PageIndex - 1) * serch.PageSize).Take(serch.PageSize);
                }

                var _allTrans = await query.Select(x => new AttendanceTrackerDto
                {
                    Id = x.Id,
                    WorkerName = x.Attendance.Employee.EmplyeeName,
                    WorkerCodeID = x.Attendance.Employee.UniqueId,
                    Date = x.CreatedAt.Date.ToString("dd/MM/yyyy"),
                    CheckInTime = x.CreatedAt.ToString("hh:mm tt"),
                    ShiftStartTime = x.ShiftStartTime,
                    ShiftEndTime = x.ShiftEndTime,
                    Status = x.Attendance.Status.ToString()
                }).ToListAsync();

                //var total = _allTrans.Count();

                return ResponseDTO.SuccessPaginatedRes(_allTrans, total, serch.PageIndex, serch.PageSize);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Error {ex.Message} - {ex.InnerException?.Message}");
            }
        }
        public async Task<byte[]> ExportAttendance()
        {
            try
            {
                var data = await _context.Attendances
                .Include(x => x.Employee)
                .ToListAsync();

                using (var workbook = new ClosedXML.Excel.XLWorkbook())
                {
                    var ws = workbook.AddWorksheet("Attendance");

                    // Header row
                    ws.Cell(1, 1).Value = "ID";
                    ws.Cell(1, 2).Value = "Employee Name";
                    ws.Cell(1, 3).Value = "Employee Code";
                    ws.Cell(1, 4).Value = "Date";
                    ws.Cell(1, 5).Value = "Check In";
                    ws.Cell(1, 6).Value = "Check Out";
                    ws.Cell(1, 7).Value = "Working Hours";
                    ws.Cell(1, 8).Value = "Status";

                    // Make header bold
                    ws.Range("A1:H1").Style.Font.Bold = true;

                    int row = 2;

                    foreach (var x in data)
                    {
                        ws.Cell(row, 1).Value = x.Id;
                        ws.Cell(row, 2).Value = x.Employee.EmplyeeName;
                        ws.Cell(row, 3).Value = x.Employee.UniqueId;
                        ws.Cell(row, 4).Value = x.CreatedAt.ToString("dd/MM/yyyy");
                        ws.Cell(row, 5).Value = x.CheckInTime.ToString(@"HH\:mm");
                        ws.Cell(row, 6).Value = x.CheckOutTime?.ToString(@"HH\:mm");//("hh:mm tt");
                        ws.Cell(row, 7).Value = x.WorkingHours.ToString(@"hh\:mm");
                        ws.Cell(row, 8).Value = x.Status.ToString();

                        row++;
                    }

                    ws.Columns().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        return content;
                    }
                }
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        private IQueryable<AttendanceModel> ApplySorting(IQueryable<AttendanceModel> query, AttendanceFilter serch)
        {
            if (string.IsNullOrEmpty(serch?.SortProperty))
                return query.OrderByDescending(m => m.Id);
            else
            {
                var isAscending = serch.IsAscending ?? true;

                switch (serch.SortProperty.Trim().ToLower())
                {
                    case "date":
                        return isAscending == true ? query.OrderBy(m => m.CheckInTime.Date) : query.OrderByDescending(m => m.CheckInTime.Date);

                    case "employeeid":
                        return isAscending ? query.OrderBy(m => m.EmployeeId) : query.OrderByDescending(m => m.EmployeeId);

                    case "checkin":
                        return isAscending ? query.OrderBy(m => m.CheckInTime) : query.OrderByDescending(m => m.CheckInTime);

                    case "checkout":
                        return isAscending ?
                            query.OrderBy(m => m.CheckOutTime) :
                            query.OrderByDescending(m => m.CheckOutTime);
                    case "id":
                        return isAscending ? query.OrderBy(m => m.Id) : query.OrderByDescending(m => m.Id);
                    default:
                        return query.OrderByDescending(m => m.Id);
                }
            }

        }

        public async Task<ResponseDTO> GetCurrentLocationName(UserCurrenLocation request, int userId = 0)
        {
            var userBranches = await _context.Users
               .Where(u => u.Id == userId)
               .SelectMany(u => u.UserBranches).Include(b=>b.Branch)
               .ToListAsync();

            if (!userBranches.Any())
                return ResponseDTO.ErrorData("No branches");

            bool isNearAnyBranch = false;
            int BranchId = 0;
            // Check if location is within allowed distance (e.g., 50 meters)
            var _trackingBranch = userBranches.Where(branch =>
                GeoHelper.GetDistanceInMeters((double)request.Latitude.Value, (double)request.Longitude.Value, branch.Branch.Latitude, branch.Branch.Longitude) <= (branch.Branch.AllowedMeters ?? 100));
            isNearAnyBranch = _trackingBranch.Any();

            if (!isNearAnyBranch)
                return ResponseDTO.ErrorData("Not allowed branch");

            return ResponseDTO.Succeeded(_trackingBranch?.FirstOrDefault().Branch.Name, userBranches);
        }

        public async Task<ResponseDTO> AttendanceDailyManagerReport()
        {
            string _MSG = "";
            List<string> ResultData = new List<string>();
            int _count = 1;

            try
            {
                DateTime reportDate = DateTime.Now.AddDays(-1);
                DayOfWeek dyOfWeek = reportDate.DayOfWeek;

                var GetActiveUsers = _context.Users.Include(v => v.LeaveRequests).Include(u => u.Parent).Include(u => u.Attendances).Include(s => s.Schedules).Where(u => u.Status == UserStatus.Active && u.ReceiveAttendanceNotification == true).OrderBy(o => o.Address).OrderBy(o => o.DepartmentCode).AsQueryable();

                var GetAttendance = _context.Attendances?.Include(a => a.Trackings).Where(t => t.CreatedAt.Date == reportDate.Date);

                var GetScheduleLines = _context.ScheduleLines?.Where(t => t.DayOfWeekID == dyOfWeek);
                var usersList = await GetActiveUsers.ToListAsync();

                var Managers = (from t in usersList.Where(u => u.ParentId != null) select t.Parent).Distinct().ToList();
                foreach (var mngr in Managers)
                {
                    var user = usersList.Where(u => u.ParentId != null && u.ParentId == mngr.Id && u.Status == UserStatus.Active && u.ReceiveAttendanceNotification == true)
                                    .OrderBy(u => u.Address)
                                    .OrderBy(o => o.DepartmentCode)
                                    .Select(u => new
                                    {
                                        u.Id,
                                        u.UniqueId,
                                        FullName = u.FirstName + " " + u.LastName,
                                        u.Address,
                                        u.DepartmentCode,

                                        Attendance = GetAttendance.Where(a => a.EmployeeId == u.Id)
                                                    .Select(a => new
                                                    {
                                                        a.Status,
                                                        a.CheckInTime,
                                                        a.CheckOutTime,
                                                        a.WorkingHours
                                                    }).FirstOrDefault(),

                                        IsOnLeave = u.LeaveRequests.Any(l => l.UserId == u.Id && l.FromDate <= reportDate && l.ToDate >= reportDate),
                                        IsOffDay = GetScheduleLines.Any(sl => sl.ScheduleId == u.ScheduleId && sl.DayOfWeekID == dyOfWeek && sl.IsOffDay)
                                    }).ToList();
                    _MSG = "";
                    _MSG = $"<table><tr style=\"background-color:#D6D1ED;\"><th>No</th><th>Worker Code</th><th>Worker Name</th><th>Worker Branch</th><th>Worker Department</th><th>Date</th><th>Check In</th><th>Check out</th><th>Working Hours out</th><th>Status</th></tr>";

                    using (var workbook = new XLWorkbook())
                    {
                        var ws = workbook.AddWorksheet("Attendance");

                        // Header row
                        ws.Cell(1, 1).Value = "ID";
                        ws.Cell(1, 2).Value = "Employee Code";
                        ws.Cell(1, 3).Value = "Employee Name";
                        ws.Cell(1, 4).Value = "Branch";
                        ws.Cell(1, 5).Value = "Department";
                        ws.Cell(1, 6).Value = "Date";
                        ws.Cell(1, 7).Value = "Check In";
                        ws.Cell(1, 8).Value = "Check Out";
                        ws.Cell(1, 9).Value = "Working Hours";
                        ws.Cell(1, 10).Value = "Status";

                        // Make header bold
                        ws.Range("A1:J1").Style.Font.Bold = true;

                        int row = 2;

                        foreach (var item in user)
                        {
                            var LastAttendanceRec = item.Attendance;
                            bool IsDayOff = item.IsOffDay;
                            string finalStatus = LastAttendanceRec?.Status.ToString() ?? "Absence";
                            bool isOnLeave = item.IsOnLeave;
                            if (IsDayOff)
                                finalStatus = "OffDay";
                            if (isOnLeave && item.Attendance == null)
                                finalStatus = "OnLeave";

                            ws.Cell(row, 1).Value = item.Id;
                            ws.Cell(row, 2).Value = item.UniqueId;
                            ws.Cell(row, 3).Value = item.FullName;
                            ws.Cell(row, 4).Value = item.Address;
                            ws.Cell(row, 5).Value = item.DepartmentCode;
                            ws.Cell(row, 6).Value = reportDate.Date.ToString("yyyy/MM/dd");
                            ws.Cell(row, 7).Value = LastAttendanceRec?.CheckInTime.ToString(@"HH\:mm") ?? "";
                            ws.Cell(row, 8).Value = LastAttendanceRec?.CheckOutTime?.ToString(@"HH\:mm") ?? "";//("hh:mm tt");
                            ws.Cell(row, 9).Value = LastAttendanceRec?.WorkingHours.ToString(@"hh\:mm") ?? "";
                            ws.Cell(row, 10).Value = finalStatus;

                            row++;
                            string backGroundColor = "#F5EBE8";
                            string TextColor = "#000000";
                            if (row % 2 == 0)
                            {
                                backGroundColor = "#F5EBE8";
                            }
                            else
                            {
                                backGroundColor = "#ffffff";
                            }
                            if (finalStatus == "CheckedIn")
                            {
                                TextColor = "#3B355A";
                            }
                            if (finalStatus == "Absence")
                            {
                                TextColor = "#8458FF";
                            }
                            if (IsDayOff || isOnLeave)
                                TextColor = "#AB99D6";


                            _MSG += $"<tr style=\"background-color:{backGroundColor};color:{TextColor};\">";
                            _MSG += $"<th>{_count}</th>";
                            _MSG += $"<th>{item.UniqueId}</th>";
                            _MSG += $"<th>{item.FullName}</th>";
                            _MSG += $"<th>{item.Address}</th>";
                            _MSG += $"<th>{item.DepartmentCode}</th>";
                            _MSG += $"<th>{reportDate.Date.ToString("yyyy/MM/dd")}</th>";
                            _MSG += $"<th>{LastAttendanceRec?.CheckInTime.ToString(@"HH\:mm") ?? ""}</th>";
                            _MSG += $"<th>{LastAttendanceRec?.CheckOutTime?.ToString(@"HH\:mm") ?? ""}</th>";
                            _MSG += $"<th>{LastAttendanceRec?.WorkingHours.ToString(@"hh\:mm") ?? ""}</th>";
                            _MSG += $"<th>{finalStatus}</th>";
                            _MSG += $"</tr>";


                            ResultData.Add(item.UniqueId);
                            _count++;
                        }
                        _MSG += "</table>";
                        _MSG += $"<br /><br /> Please donot replay to this Email - رجاء عدم الرد على هذا الإيميل";

                        try
                        {
                            ws.Columns().AdjustToContents();
                        }
                        catch (ArgumentOutOfRangeException ex)
                        {
                            Console.WriteLine("Error adjusting column widths: " + ex.Message);
                        }
                        using (var stream = new MemoryStream())
                        {
                            workbook.SaveAs(stream);
                            stream.Position = 0;
                            try
                            {
                                await emailSender.SendEmailAsync(mngr.Email, "Attendance Daily Report", _MSG, null, false, stream, true);
                            }
                            catch (Exception ex)
                            {
                            }
                        }
                    }
                    _MSG = "";
                }
                return ResponseDTO.Succeeded(_data: ResultData);

            }
            catch (Exception ex)
            {
                _MSG = $"{ex.Message} - {ex.InnerException?.Message} - {ex.StackTrace}";
                return ResponseDTO.Error(_MSG);
            }
        }

        public async Task<ResponseDTO> DailyReport(AttendanceReportFilter? data = null)
        {
            try
            {
                var ResultData = await GetAttendanceDailyData(data);
                return ResponseDTO.Succeeded(_data: ResultData);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Error {ex.Message} - {ex.InnerException?.Message}");
            }
        }

        public async Task<ResponseDTO> AttendanceDailyReport(AttendanceReportFilter? data = null)
        {
            string _MSG = "";
            List<string> ResultData = new List<string>();
            int _count = 1;
            try
            {
                var AttendaceData = await GetAttendanceDailyData(data);

                _MSG = "";
                _MSG = $"<table><tr style=\"background-color:#D6D1ED;\"><th>No</th><th>Worker Code</th><th>Worker Name</th><th>Worker Branch</th><th>Worker Department</th><th>Date</th><th>Check In</th><th>Check out</th><th>Working Hours out</th><th>Status</th></tr>";
                using (var workbook = new ClosedXML.Excel.XLWorkbook())
                {
                    var ws = workbook.AddWorksheet("Attendance");

                    // Header row
                    ws.Cell(1, 1).Value = "ID";
                    ws.Cell(1, 2).Value = "Employee Code";
                    ws.Cell(1, 3).Value = "Employee Name";
                    ws.Cell(1, 4).Value = "Branch";
                    ws.Cell(1, 5).Value = "Department";
                    ws.Cell(1, 6).Value = "Date";
                    ws.Cell(1, 7).Value = "Check In";
                    ws.Cell(1, 8).Value = "Check Out";
                    ws.Cell(1, 9).Value = "Working Hours";
                    ws.Cell(1, 10).Value = "Status";

                    // Make header bold
                    ws.Range("A1:J1").Style.Font.Bold = true;

                    int row = 2;

                    foreach (var item in AttendaceData)
                    {
                        ws.Cell(row, 1).Value = item.Id;
                        ws.Cell(row, 2).Value = item.WorkerCodeID;
                        ws.Cell(row, 3).Value = item.WorkerName;
                        ws.Cell(row, 4).Value = item.BranchName;
                        ws.Cell(row, 5).Value = item.DepartmentCode;
                        ws.Cell(row, 6).Value = item.TransDate;// reportDate.Date.ToString("yyyy/MM/dd");
                        ws.Cell(row, 7).Value = item.CheckInTime;//LastAttendanceRec?.CheckInTime.ToString(@"HH\:mm") ?? "";
                        ws.Cell(row, 8).Value = item.CheckOutTime;//LastAttendanceRec?.CheckOutTime?.ToString(@"HH\:mm") ?? "";//("hh:mm tt");
                        ws.Cell(row, 9).Value = item.WorkingHours;//LastAttendanceRec?.WorkingHours.ToString(@"hh\:mm") ?? "";
                        ws.Cell(row, 10).Value = item.Status;//finalStatus;



                        _MSG += $"<tr style=\"background-color:{item.BackGroundColor};color:{item.TextColor};\">";
                        _MSG += $"<th>{_count}</th>";
                        _MSG += $"<th>{item.WorkerCodeID}</th>";
                        _MSG += $"<th>{item.WorkerName}</th>";
                        _MSG += $"<th>{item.BranchName}</th>";
                        _MSG += $"<th>{item.DepartmentCode}</th>";
                        _MSG += $"<th>{item.TransDate}</th>";
                        _MSG += $"<th>{item.CheckInTime ?? ""}</th>";
                        _MSG += $"<th>{item.CheckOutTime ?? ""}</th>";
                        _MSG += $"<th>{item.WorkingHours ?? ""}</th>";
                        _MSG += $"<th>{item.Status}</th>";
                        _MSG += $"</tr>";


                        ResultData.Add(item.WorkerCodeID);

                    }
                    _MSG += "</table>";
                    _MSG += $"<br /><br /> Please donot replay to this Email - رجاء عدم الرد على هذا الإيميل";

                    ws.Columns().AdjustToContents();


                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        stream.Position = 0;
                        try
                        {
                            await emailSender.SendEmailAsync("ceo-office@meena-health.com", "Attendance Daily Report", _MSG, "m.emara@meena-health.com", false, stream);
                        }
                        catch (Exception ex)
                        {
                        }
                        _MSG = "";
                        return ResponseDTO.Succeeded(_data: ResultData);
                    }

                }

            }
            catch (Exception ex)
            {
                _MSG = $"{ex.Message} - {ex.InnerException?.Message} - {ex.StackTrace}";
                return ResponseDTO.Error(_MSG);
            }
        }

        public async Task<List<AttendanceToExcelDto>> GetAttendanceDailyData(AttendanceReportFilter? data = null)
        {
            string _MSG = "";
            List<string> ResultData = new List<string>();
            var _dataFinal = new List<AttendanceToExcelDto>();
            int _count = 1;
            try
            {
                DateTime reportDate = DateTime.Now.AddDays(-1);
                if (data?.TransDate != null)
                    reportDate = data?.TransDate ?? DateTime.Now.AddDays(-1);

                DayOfWeek dyOfWeek = reportDate.DayOfWeek;

                var GetActiveUsers = _context.Users.Include(v => v.LeaveRequests).Include(u => u.Attendances).Include(s => s.Schedules).Include(u => u.Parent).Where(u => u.Status == UserStatus.Active && u.ReceiveAttendanceNotification == true).OrderBy(o => o.Address).OrderBy(o => o.DepartmentCode).AsQueryable();

                if (data?.ManagerId is int managerId && managerId != 0)
                {
                    if (data.DirectOnly)
                        GetActiveUsers = GetActiveUsers.Where(a => a.ParentId == managerId);
                    else
                    {
                        // the whole team: direct reports and everyone under them, to the last level
                        var team = await LoqaHR.Services.Employee.OrgHierarchy.SubordinateIdsAsync(_context, managerId);
                        GetActiveUsers = GetActiveUsers.Where(a => team.Contains(a.Id));
                    }
                }

                if (data != null && !string.IsNullOrEmpty(data.SearchProperty))
                {
                    string _serchTxt = data.SearchProperty?.ToLower() ?? "";
                    GetActiveUsers = GetActiveUsers.Where(e =>
                       e.UniqueId != null && e.UniqueId.Contains(_serchTxt)
                    || e.FirstName != null && e.FirstName.Contains(_serchTxt)
                    || e.LastName != null && e.LastName.Contains(_serchTxt)
                    || e.UserName != null && e.UserName.Contains(_serchTxt)
                    || e.Email != null && e.Email.Contains(_serchTxt)
                    ).AsQueryable();
                }

                var GetAttendance = _context.Attendances?.Include(a => a.Trackings).Where(t => t.CreatedAt.Date == reportDate.Date);

                var GetScheduleLines = _context.ScheduleLines?.Where(t => t.DayOfWeekID == dyOfWeek);
                var user = await GetActiveUsers.ToListAsync();
                int row = 2;
                foreach (var item in user)
                {
                    AttendanceToExcelDto newRow = new AttendanceToExcelDto();
                    var LastAttendanceRec = GetAttendance.Where(t => t.EmployeeId == item.Id).FirstOrDefault();

                    var UserSchdule = item.Schedule;

                    bool IsDayOff = GetScheduleLines?.Any(l => l.ScheduleId == UserSchdule.Id && l.IsOffDay) ?? false;


                    string finalStatus = LastAttendanceRec?.Status.ToString() ?? "Absence";

                    var leaveRequest = item.LeaveRequests.FirstOrDefault(l => l.UserId == item.Id && l.FromDate.Date <= reportDate.Date && l.ToDate.Date >= reportDate.Date);
                    bool isOnLeave = false;
                    if (leaveRequest != null && LastAttendanceRec == null)
                        isOnLeave = true;
                    if (IsDayOff)
                        finalStatus = "OffDay";
                    if (isOnLeave)
                        finalStatus = "OnLeave";

                    newRow.Id = item.Id;
                    newRow.WorkerCodeID = item.UniqueId;
                    newRow.WorkerName = item.GetFullName();
                    newRow.ManagerName = item.Parent?.GetFullName();
                    newRow.BranchName = item.Address;
                    newRow.DepartmentCode = item.DepartmentCode;
                    newRow.TransDate = reportDate.Date.ToString("yyyy/MM/dd");
                    newRow.CheckInTime = LastAttendanceRec?.CheckInTime.ToString(@"HH\:mm") ?? "";
                    newRow.CheckOutTime = LastAttendanceRec?.CheckOutTime?.ToString(@"HH\:mm") ?? "";//("hh:mm tt");
                    newRow.WorkingHours = LastAttendanceRec?.WorkingHours.ToString(@"hh\:mm") ?? "";
                    newRow.Status = finalStatus;

                    row++;
                    string backGroundColor = "#F5EBE8";
                    string TextColor = "#000000";
                    if (row % 2 == 0)
                    {
                        backGroundColor = "#F5EBE8";
                    }
                    else
                    {
                        backGroundColor = "#ffffff";
                    }
                    if (finalStatus == "CheckedIn")
                    {
                        TextColor = "#3B355A";
                    }
                    if (finalStatus == "Absence")
                    {
                        TextColor = "#8458FF";
                    }
                    if (IsDayOff || isOnLeave)
                        TextColor = "#AB99D6";
                    newRow.BackGroundColor = backGroundColor;
                    newRow.TextColor = TextColor;

                    _count++;
                    _dataFinal.Add(newRow);
                }
                return _dataFinal;
            }
            catch (Exception ex)
            {
                return _dataFinal;
            }
        }
        public async Task<ResponseDTO> AbsenceNotification()
        {
            string _MSG = "";
            List<string> ResultData = new List<string>();
            int _count = 1;
            try
            {
                var user = await _context.Users.Include(a => a.Attendances).Include(p => p.Parent).Include(b => b.UserBranches).ThenInclude(b => b.Branch).Where(u => u.Status == UserStatus.Active && u.ReceiveAttendanceNotification == true).ToListAsync();
                foreach (var item in user)
                {
                    if (item.Attendances == null || item.Attendances?.Count < 1)
                    {
                        try
                        {
                            string _name = $"{item.FirstName} - {_count}";

                            _MSG = "";
                            string linkURL = "<b>For Android - لنظام أندرويد</b> use this - استخدم هذا الرابط <a href=\"https://play.google.com/store/apps/details?id=com.technology.employeeapp\">Link</a>";
                            string IOSLink = "<br /><b>For IOS - لنظام AOS</b> use this <a href=\"https://apps.apple.com/us/app/meena-self-service/id6749280500/\">Link</a>";
                            string PasswordIssueEn = "If you have forgotten your password, please reset it <b>Now you can use your user name or email to get the OTP</b> .<br />If you are still unable to access the application or do not receive a response, please send your data to the support team for further assistance.";
                            string PasswordIssueAr = "في حال نسيت كلمة المرور يمكن استرجاعها من شاشة نسيان كلمة المرور ";
                            PasswordIssueAr += "<br /><b>الأن يمكنك الاسترجاع باستخدم البريد الإلكتروني أو أسم المستخدم</b>";
                            PasswordIssueAr += "<br /> في حال لم يصلك ال OTP رجاء تواصل مع إيميل الدعم الفني";
                            _MSG += $"Dear <b>{item.FirstName}</b>.";
                            _MSG += "We kindly ask you to read this carefully - رجاء قراءة الإيميل بعناية شديدة.";
                            _MSG += $"<br />Please use the new application for your attendance, as we cannot find any record for you in the system.";
                            //_MSG += $"<br /><b>As we can not find any Record for you on the system</b>";
                            //_MSG += $"<br /><br /> Please download Hala Meena Application from the below Link - لتحميل التطبيق";
                            _MSG += $"<table><tr><th>English</th> <th>Details</th> <th>التفاصيل</th> <th>عربي</th> </tr>";
                            _MSG += $"<tr><td>User Name</td> <td>{item.UserName}</td><td>{item.UserName}</td> <td>اسم المستخدم</td></tr>";
                            _MSG += $"<tr style=\"background-color:#FEC288;\"><td>Download For Android</td> <td>{linkURL}</td><td>{linkURL}</td> <td>تحميل لنظام أندرويد</td></tr>";
                            _MSG += $"<tr><td>Download For IOS</td> <td>{IOSLink}</td><td>{IOSLink}</td> <td>تحميل لنظام IOS</td></tr>";
                            _MSG += $"<tr style=\"background-color:#FEC288;\"><td>Branch</td> <td>You have been assigned to {item.UserBranches?.FirstOrDefault().Branch.Name}</td> <td>أنت مسجل حاليا في فرع {item.UserBranches?.FirstOrDefault().Branch.Name}</td> <td>الفرع</td></tr>";
                            _MSG += "<tr><td>Branch Issues</td> <td>If you are working at a different branch, please ask your manager to submit a request to the HR team to update your assigned branch.</td><td>في حال كنت في فرع آخر الرجاء الطلب من مديرك رفع طلب لشؤون الموظفين لتعديل الفرع الخاص بك </td> <td>مشاكل تعريف الفرع</td></tr>";
                            _MSG += $"<tr style=\"background-color:#FEC288;\"><td>Password Issues</td> <td>{PasswordIssueEn}</td><td>{PasswordIssueAr}</td> <td>مشكلة بكلمة المرور</td></tr>";
                            _MSG += $"<tr><td>Forget</td> <td>Please use Excuse Request if you forget to check in or out</td><td>ف حال نسيت البصمة يرجى استخدم نموذج طلب الاستئذان</td> <td>نسيان البصمة</td></tr>";
                            _MSG += "</table>";
                            //_MSG += $"<br /><b>For Android - لنظام أندرويد</b> use this <a href=\"https://play.google.com/store/apps/details?id=com.technology.employeeapp\">Link</a>";
                            //_MSG += $"<br /><b>For IOS - لنظام AOS</b> use this <a href=\"https://apps.apple.com/us/app/meena-self-service/id6749280500/\">Link</a>";
                            //_MSG += $"<br /><br /><b>If you have forgotten your password, please reset it. User Name is {item.UserName}.</b>";
                            //_MSG += $"<br /><br /><b>You have been assigned to ({item.Branches?.FirstOrDefault().Name}) Branch.</b>";
                            //_MSG += $"<br /><br />If you are still unable to access the application or do not receive a response, please send your phone number to the support team for further assistance.";

                            //_MSG += $"<br /><br /><b>أنت حاليا مسجل على فرع ({item.Branches?.FirstOrDefault().Name}).</b>";
                            _MSG += $"<br /><br />";
                            //_MSG += $"<br /><br />رجاء في حال لم تعمل كلمة المرور الذهاب لشاشة نسيان كلمة المرور";
                            //_MSG += $"<br /><br />و في حال لم يصل OTP  يرجى إرسال رقم الجوال لتحديثه بالنظام";
                            _MSG += $"<br /><br /> Please don not replay to this Email - رجاء عدم الرد على هذا الإيميل";
                            _MSG += $"<br /><br />Attached User Manual.<br /> Thank you for your cooperation.";
                            string ParentEmail = "";

                            if (item.Parent != null && !string.IsNullOrEmpty(item.Parent.Email) && item.Parent.ReceiveAttendanceNotification == true && item.Parent.Status == UserStatus.Active)
                                ParentEmail = item.Parent.Email;

                            await emailSender.SendEmailAsync(item.Email, "Missing Attendance - Read carefully", _MSG, ParentEmail, true);
                            ResultData.Add(_name);
                            _count++;
                        }
                        catch (Exception ex)
                        {

                        }
                    }
                }
                return ResponseDTO.Succeeded(_data: ResultData);
            }
            catch (Exception ex)
            {
                _MSG = $"{ex.Message} - {ex.InnerException?.Message} - {ex.StackTrace}";
                return ResponseDTO.Error(_MSG);
            }
        }

        public async Task<ResponseDTO> ApplyAttendanceRuleEngine(TimeSheet sheet, ScheduleModel shift)
        {
            //ApplyLate(sheet, shift);
            //ApplyEarlyLeave(sheet, shift);
            //ApplyOvertime(sheet, shift);
            return ResponseDTO.Succeeded();
        }

        public async Task<ResponseDTO> ResolveInOut(List<TrackingModel> logs, ScheduleModel shift)
        {
            var data = new
            {
                In = logs.FirstOrDefault(x => x.Type == TrackingTypeEnum.CheckedIn)?.CreatedAt,
                Out = logs.LastOrDefault(x => x.Type == TrackingTypeEnum.CheckedOut)?.CreatedAt
            };

            return ResponseDTO.Succeeded(_data: data);
        }

    }
}


//
//Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1lIjoiZW1wbG95ZWUiLCJqdGkiOiI4ODEzNjJiZi01ODU0LTRjNWEtOTdkZi0xZjU3MmUyMjk1NjEiLCJpZCI6IjQiLCJodHRwOi8vc2NoZW1hcy5taWNyb3NvZnQuY29tL3dzLzIwMDgvMDYvaWRlbnRpdHkvY2xhaW1zL3JvbGUiOlsiYWRtaW4iLCJ1c2VyIl0sImV4cCI6MTc4NTE0ODEzNSwiaXNzIjoiaHR0cDovL2xvY2FsaG9zdDo1MDAwIiwiYXVkIjoiaHR0cDovL2xvY2FsaG9zdDo0MjAwIn0.H8Ng1tsPWUKFOhYVXtfhb2oz0z_12BIMUV0Q3b3rdvU




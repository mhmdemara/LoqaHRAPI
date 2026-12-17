using DocumentFormat.OpenXml.Spreadsheet;
using LoqaHR.ERPBasicCofig.Model;
using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;
using LoqaHR.Dtos.Device;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.ViewModels.Device;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Helpers;
using LoqaHR.Services.Schedule;
using LoqaHR.Services.Settings;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using static LoqaHRAPI.Routes.APIRoutes;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class AttendanceController : BaseController
    {
        private readonly AppDbContext _context;
        private readonly ILogger _loger;
        private readonly INotification _notification;
        private readonly IWebHostEnvironment _webHostEnvironment;

        private readonly ITenantSettings _tenantSettings;
        private readonly IAttendanceValidator AttenSrvs;
        private readonly IScheduleManager ScheduleSrvs;

        public AttendanceController(AppDbContext context,
            INotification notification,
            IWebHostEnvironment webHostEnvironment,
            IAttendanceValidator _attenSrvs,
            ITenantSettings tenantSettings,
            IScheduleManager ScheduleManager, ILogger loger)
        {
            _context = context;
            _notification = notification;
            _webHostEnvironment = webHostEnvironment;
            AttenSrvs = _attenSrvs;
            ScheduleSrvs = ScheduleManager;
            _loger = loger;
            _tenantSettings = tenantSettings;
        }

        [HttpPost(APIRoutes.Attendance.AbsenceNotification)]
        public async Task<IActionResult> AbsenceNotification()
        {
            var _result = await AttenSrvs.AbsenceNotification();
            return Ok(_result);
        }
        [HttpPost(APIRoutes.Attendance.PostProof)]
        public async Task<IActionResult> PostProof(IFormFile file)
        {
            var attendance = await _context.Attendances.FirstOrDefaultAsync(x => x.EmployeeId == HttpContext.GetUserId() && x.CreatedAt.Date == DateTime.Now.Date);

            if (attendance == null)
                return BadRequest("No attendance found");

            if (file == null)
                return BadRequest("Invalid file");

            try
            {
                string extension = Path.GetExtension(file.FileName);
                var UniqueFileName = $@"{attendance.Id}_{DateTime.Now.Ticks}" + extension;
                var filePath = $"{_webHostEnvironment.WebRootPath}\\AttendanceImages\\{UniqueFileName}";

                // Full path to file in temp location
                if (file.Length > 0)
                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await file.CopyToAsync(stream);
                TrackingModel tracking = new()
                {
                    AttendanceId = attendance.Id,
                    Type = TrackingTypeEnum.ProofPost,
                    ImageUrl = UniqueFileName,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                await _context.AddAsync(tracking);
                await _context.SaveChangesAsync();

            }
            catch (Exception)
            {
                return BadRequest("Something went wrong while saving file");
            }

            var _result = ResponseDTO.Succeeded("Updated", "Updated");
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Attendance.ExportToExcel)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> ExportToExcel()
        {
            var _result = await AttenSrvs.ExportAttendance();
            return File(_result,
           "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "AttendanceReport.xlsx");
        }

        [HttpPost(APIRoutes.Attendance.GetLocationName)]
        public async Task<IActionResult> GetLocationName([FromBody] UserCurrenLocation request)
        {
            var _result = await AttenSrvs.GetCurrentLocationName(request);
            return Ok(_result);
        }
        [HttpPost(APIRoutes.Attendance.StatusUpdate)]
        public async Task<IActionResult> AttendancedStatusUpdate([FromBody] UpdateStatusRequest request)
        {
            if (request.Latitude == null || request.Longitude == null) return BadRequest("Location is required");


            var attendance = await _context.Attendances!
                .Where(x => x.EmployeeId == HttpContext.GetUserId() && x.CreatedAt.Date == DateTime.Now.Date)
                .AsNoTracking()
                .Select(x => new AttendanceModel { Id = x.Id })
                .FirstOrDefaultAsync();

            if (attendance == null) return BadRequest("CheckIn first");

            TrackingModel tracking = new TrackingModel
            {
                AttendanceId = attendance.Id,
                Accuracy = request.Accuracy,
                Activity = request.Activity,
                BatteryPercentage = request.BatteryPercentage!.Value,
                IsGPSOn = request.IsGPSOn,
                IsWifiOn = request.IsWifiOn,
                Latitude = request.Latitude.Value,
                Longitude = request.Longitude.Value,
                IsMock = request.IsMock,
                Type = request.Status.Equals("still") ? TrackingTypeEnum.Still : TrackingTypeEnum.Travelling,
                SignalStrength = request.SignalStrength,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
            };

            try
            {
                await _context.AddAsync(tracking);
                await _context.SaveChangesAsync();
            }
            catch (Exception)
            {
                return BadRequest("Unable to update status");
            }
            var _result = ResponseDTO.Succeeded("Status updated", "Status updated");
            return Ok(_result);
        }

        [HttpPost(APIRoutes.Attendance.CheckInOut)]
        public async Task<IActionResult> CheckInOut([FromBody] CheckInOutRequest request)
        {
            DateTime _timeNow = DateTime.Now;
            int AttendanceId = 0;
            TrackingTypeEnum _TrackingTypeEnum = TrackingTypeEnum.CheckedIn;
            var allowAdmin = (await _tenantSettings.CurrentAsync()).Bool(TenantSettingsCatalog.Keys.AllowAdminAttendance);

            var isAdmin = (HttpContext?.User?.IsInRole("admin") ?? false ) && allowAdmin;
            
            var userId = HttpContext.GetUserId();
            try
            {
                if (string.IsNullOrEmpty(request.Status))
                    return BadRequest("Status is required");
                int ShiftId = 1;

                if (!request.Status.Equals("checkin") && !request.Status.Equals("checkout"))
                    return BadRequest("Invalid status");

                if (request.Latitude == null || request.Longitude == null)
                    return BadRequest("Location is required");


                var now = DateTime.Now;
                //TODO: Duplicate request validation
                var attendanceList = await _context.Attendances
                        .Where(x => x.CreatedAt.Date == DateTime.Now.Date && x.EmployeeId == userId).ToListAsync();

                var attendance = attendanceList.OrderByDescending(o => o.CreatedAt).FirstOrDefault();

                if (attendance != null)
                {
                    TimeSpan differentTime = _timeNow - attendance.CreatedAt;
                    TimeSpan _TimeSpan = new TimeSpan(0, 3, 0);
                    if (differentTime < _TimeSpan)
                        return BadRequest($"Allow only evry three minutes, Please Wait for {differentTime.Minutes} minutes");
                }

                DayOfWeek dayOfWeek = now.DayOfWeek;
                var Getuser = await _context.Users
                     .Where(x => x.Id == userId)
                     .Include(x => x.Schedules)
                     .ThenInclude(x => x.ScheduleLines)
                     .FirstOrDefaultAsync();

                var firstSchedule = Getuser?.Schedule;

                var todayLine = firstSchedule?.ScheduleLines?.Where(s => s.DayOfWeekID == dayOfWeek);
                if (attendance != null && request.Status.Equals("checkin"))
                {
                    int MultiLineToday = 0;

                    if (firstSchedule.ScheduleLines != null)
                    {
                        MultiLineToday = todayLine.Count();
                        int attendCount = attendanceList.Count();
                        if (attendCount >= MultiLineToday)
                        {
                            return BadRequest($"Already checked in {MultiLineToday} times");
                        }

                        if (MultiLineToday < 2)
                        {
                            return BadRequest("Already checked in!");
                        }
                        else
                        {
                            ShiftId = attendCount + 1;
                        }
                    }
                    else
                    {
                        return BadRequest("Already checked in!!");
                    }
                }
                if (firstSchedule?.IsNightShift == true && attendance == null) //&& todayLine.FirstOrDefault() != null)
                {
                    attendanceList = await _context.Attendances
                        .Where(x => x.CreatedAt.Date == DateTime.Now.AddDays(-1).Date && x.EmployeeId == userId).ToListAsync();
                    attendance = attendanceList.OrderByDescending(o => o.CreatedAt).FirstOrDefault();
                }
                if (attendance == null && request.Status.Equals("checkout"))
                {
                    if (firstSchedule != null && firstSchedule.FirstLine != null && firstSchedule.IsNightShift == false)
                        return BadRequest("Check in first");
                }

                // Fetch branches assigned to the user
                var userBranches = await _context.Users
                    .Where(u => u.Id == userId)
                    .SelectMany(u => u.UserBranches)
                    .Include(b => b.Branch)
                    .ToListAsync();

                if (!userBranches.Any())
                    return BadRequest("No branches assigned to this user");

                bool isNearAnyBranch = false;
                int BranchId = 0;
                // Check if location is within allowed distance (e.g., 50 meters)
                var _trackingBranch = userBranches.Where(branch =>
                    GeoHelper.GetDistanceInMeters((double)request.Latitude.Value, (double)request.Longitude.Value, branch.Branch.Latitude, branch.Branch.Longitude) <= (branch.Branch.AllowedMeters ?? 200));
                isNearAnyBranch = _trackingBranch.Any();

                if (!isNearAnyBranch && !isAdmin)
                    return BadRequest("User location is not within allowed branch area");


                BranchId = _trackingBranch?.FirstOrDefault()?.BranchId ?? (userBranches?.FirstOrDefault()?.BranchId ?? 0);
                if (request.Status.Equals("checkin"))
                {
                    if (attendance == null || attendance.Status != AttendanceStatus.CheckedIn)
                    {
                        AttendanceModel att = new AttendanceModel
                        {
                            EmployeeId = userId,
                            CreatedAt = now,
                            UpdatedAt = now,
                            CheckInTime = now,
                            ScheduleId = firstSchedule.Id,
                            ShiftId = ShiftId,
                            Status = AttendanceStatus.CheckedIn
                        };

                        try
                        {
                            await _context.AddAsync(att);
                            await _context.SaveChangesAsync();
                        }
                        catch (Exception)
                        {
                            return BadRequest("Db insert failed");
                        }

                        _TrackingTypeEnum = TrackingTypeEnum.CheckedIn;
                        AttendanceId = att.Id;
                        await _notification.PostCheckInOut(userId, AttendanceNotificationType.CheckIn);
                    }
                    else
                    {
                        return BadRequest("Already checked in!!!");
                    }
                }
                else
                {
                    if (attendance != null && attendance.Status != AttendanceStatus.CheckedOut)
                    {
                        attendance.Status = AttendanceStatus.CheckedOut;
                        attendance.CheckOutTime = now;
                        attendance.UpdatedAt = now;

                        _context.Update(attendance);
                        await _context.SaveChangesAsync();

                        _TrackingTypeEnum = TrackingTypeEnum.CheckedOut;
                        AttendanceId = attendance.Id;
                        await _notification.PostCheckInOut(userId, AttendanceNotificationType.CheckOut);
                    }
                    else
                    {
                        return BadRequest($"Already checked out {attendance?.Status}");
                    }
                }
                //if(AttendanceId != 0)
                {
                    TrackingModel tracking = new TrackingModel
                    {
                        Accuracy = 100,
                        AttendanceId = AttendanceId == 0 ? null : AttendanceId,
                        CreatedAt = now,
                        UpdatedAt = now,
                        BatteryPercentage = request.BatteryPercentage.Value,
                        IsGPSOn = request.IsLocationOn,
                        IsWifiOn = request.IsWifiOn,
                        Latitude = request.Latitude.Value,
                        Longitude = request.Longitude.Value,
                        IsMock = request.IsMock,
                        SignalStrength = request.SignalStrength,
                        Type = _TrackingTypeEnum,
                        ShiftStartTime = firstSchedule?.FirstLine?.StartTime ?? new TimeSpan(0),
                        ShiftEndTime = firstSchedule?.FirstLine?.EndTime ?? new TimeSpan(24, 59, 59),
                        BranchID = BranchId == 0 ? null : BranchId,
                        ScheduleId = firstSchedule?.Id ?? null,
                        EmployeeId = userId,
                        ShiftId = ShiftId
                    };

                    try
                    {
                        await _context.AddAsync(tracking);
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception ex)
                    {
                        _loger.LogError(ex.ToString());
                        AppLogHelper.CreateLogStatic($"CheckInOut", $"Steps To Error - employee ID {userId} - {ex.Message} ");
                        return BadRequest($"Db insert failed {ex.Message}");
                    }
                }
                var _result = ResponseDTO.Succeeded("Status updated", "Status updated");
                return Ok(_result);
            }
            catch (Exception ex)
            {
                _loger.LogError(ex.ToString());
                AppLogHelper.CreateLogStatic($"CheckInOut", $"Exception - employee ID {userId} - {ex.Message} ");
                return BadRequest($"Exception {ex.Message}");
            }
        }

        /// <summary>
        /// One day of the manager's team: everyone under him at every level (DirectOnly=true: direct reports only),
        /// with each employee's direct manager.
        /// </summary>
        [HttpGet(APIRoutes.Attendance.MyTeamAttendanceReport)]
        [HttpGet(APIRoutes.Attendance.MyTeamAttendance)]
        public async Task<IActionResult> MyTeamAttendanceReport([FromQuery] AttendanceReportFilter? data)
        {
            if (data == null)
                data = new AttendanceReportFilter();
            data.ManagerId = HttpContext.GetUserId();
            var _result = await AttenSrvs.DailyReport(data);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Attendance.AttendanceReport)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> AttendanceReport([FromQuery] AttendanceReportFilter? data)
        {
            var _result = await AttenSrvs.DailyReport(data);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Attendance.StatusCheckingForDevice)]
        public async Task<IActionResult> StatusCheckingForDevice(string? DeviceId)
        {
            var _result = await AttenSrvs.CheckStatus(DeviceId);
            return Ok(_result);
        }
        [HttpGet(APIRoutes.Attendance.StatusChecking)]
        public async Task<IActionResult> CheckStatus()
        {
            var _result = await AttenSrvs.CheckStatus("");
            return Ok(_result);
        }

        /// <summary>Attendance history of the manager's team, every level under him (DirectOnly=true: direct reports only).</summary>
        [HttpGet(APIRoutes.Attendance.GetMyTeamHistory)]
        public async Task<IActionResult> GetMyTeamHistory([FromQuery] AttendanceFilter? serch = null)
        {
            if (serch == null)
            {
                serch = new AttendanceFilter();
            }
            serch.ManagerId = HttpContext.GetUserId();
            var _result = await AttenSrvs._allTrans(serch);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Attendance.GetAttendanceHistory)]
        public async Task<IActionResult> GetHistory([FromQuery] AttendanceFilter? serch = null)
        {
            if (serch == null)
            {
                serch = new AttendanceFilter();
            }

            var _result = await AttenSrvs._allTrans(serch, HttpContext.GetUserId());
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Attendance.GetAllAttendanceHistory)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllHistory([FromQuery] AttendanceFilter serch = null)
        {
            var _result = await AttenSrvs._allTrans(serch);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Attendance.GetAllAttendanceTracker)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllAttendanceTracker([FromQuery] AttendanceFilter serch = null)
        {
            var _result = await AttenSrvs.GetAllAttendanceTracker(serch);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Attendance.AttendanceDailyReport)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> AttendanceDailyReport()
        {
            var _result = await AttenSrvs.AttendanceDailyReport();
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Attendance.AttendanceDailyManagerReport)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> AttendanceDailyManagerReport()
        {
            var _result = await AttenSrvs.AttendanceDailyManagerReport();
            return Ok(_result);
        }
    }
}

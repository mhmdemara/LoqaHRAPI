using LoqaHR.Core;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Leave;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Access.Models.WorkerRequestsModel;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.ReviewBalances
{
    public class ReviewBalancesRepo : IReviewBalances
    {
        private readonly AppDbContext _context;

        public ReviewBalancesRepo(AppDbContext context)
        {
            _context = context;
        }


        public async Task<ResponseDTO> GetEOSBalance(int userId)
        {
            var users = await _context.Users.Where(c => c.Id == userId).FirstOrDefaultAsync();
            try
            {

                DateTime NewJoinDate = users?.DateOfJoining == null ? DateTime.UtcNow.AddMonths(-1) : (DateTime)users.DateOfJoining;

                int TotalDays = DateTime.UtcNow.Day - NewJoinDate.Day + 1;
                int TotalMonths = DateTime.UtcNow.Month - NewJoinDate.Month;
                int totalYears = DateTime.UtcNow.Year - NewJoinDate.Year;
                int RemainingMonths = TotalMonths;
                if (TotalDays < 0)
                {
                    RemainingMonths = TotalMonths - 1;
                }
                if (TotalMonths < 0)
                {
                    RemainingMonths = 12 + RemainingMonths;
                    totalYears = totalYears - 1;
                }
                var requests = new
                {
                    FullName = users.GetFullName(),
                    JoinDate = users.DateOfJoining,
                    Days = TotalDays,
                    Months = RemainingMonths,
                    Years = totalYears,
                    TotalAmount = 0//users.BaseSalary
                };
                return new ResponseDTO
                {
                    IsSuccess = true,
                    Data = requests
                };
            }
            catch (Exception ex)
            {
                return new ResponseDTO
                {
                    Message = ex.Message + " " + ex.StackTrace
                };
            }
        }

        public async Task<decimal> GetVacationBalanceDays(AppUser user, int leaveTypeId, DateTime? untilDate = null)
        {
            if (leaveTypeId <= 0 || user == null)
                return 0;

            untilDate ??= DateTime.UtcNow;

            try
            {
                // 1️⃣ Opening Balance
                var opening = await _context.LeaveTracker
                    .Include(x => x.LeaveType)
                    .Where(x =>
                        x.UserId == user.Id &&
                        x.LeaveTypeId == leaveTypeId &&
                        x.IsOpeningBalance &&
                        x.TransDate <= untilDate)
                    .OrderByDescending(x => x.TransDate)
                    .FirstOrDefaultAsync();

                var leaveType = opening?.LeaveType
                    ?? await _context.LeaveTypes.FirstOrDefaultAsync(x => x.Id == leaveTypeId);



                if (leaveType == null)
                    return 0;

                if (leaveType.Gender != UserGenderAll.All)
                {
                    if ((user.Gender == UserGender.Female && leaveType.Gender != UserGenderAll.Female) || (user.Gender == UserGender.Male && leaveType.Gender != UserGenderAll.Male))
                        return 0;
                }

                // 2️⃣ Join date
                DateTime startDate = user.DateOfJoining ?? DateTime.UtcNow.AddMonths(-1);

                if ((untilDate.Value - startDate).Days < leaveType.TakeAfter)
                    return 0;

                decimal openingDays = opening?.Days ?? 0;
                if (opening != null)
                    startDate = opening.TransDate;

                int workingDays = (untilDate.Value - startDate).Days;
                decimal perDay = (leaveType.Days / leaveType.PayEvery) / 365m;
                decimal accruedDays = 0;
                if (leaveType.DependsOnWorkingDays)
                {
                    accruedDays = workingDays * perDay;
                }
                else
                {
                    int WorkingYears = (untilDate.Value.Year - startDate.Year) + 1;
                    accruedDays = leaveType.Days * WorkingYears;
                }

                // 4️⃣ Adjustments
                decimal adjustments = await _context.LeaveTracker
                    .Where(x =>
                        x.UserId == user.Id &&
                        x.LeaveTypeId == leaveTypeId &&
                        !x.IsOpeningBalance &&
                        x.TransDate >= startDate)
                    .SumAsync(x => (decimal?)x.Days) ?? 0;

                // 5️⃣ Consumption
                decimal consumed = await _context.LeaveRequests
                    .Where(x =>
                        x.UserId == user.Id &&
                        x.LeaveTypeId == leaveTypeId &&
                        x.FromDate >= startDate &&
                        x.IsCanceled != null &&
                        x.IsCanceled == false &&
                        x.Status == RequestStatus.Approved)
                    .SumAsync(x => (decimal?)x.DeductedDays) ?? 0;

                return Math.Round(openingDays + accruedDays + adjustments - consumed, 2);
            }
            catch (Exception ex)
            {
                // log ex here
                return 0;
            }
        }

        public async Task<decimal> GetVacationBalanceDaysOld(AppUser users, int _leaveTypeId, DateTime? _untilDate = null)
        {
            try
            {
                LeaveTracker? levTracker = new LeaveTracker();
                LeaveTypeModel? levType = new LeaveTypeModel();
                decimal _TotalOpeningDays = 0;
                decimal _TotalAccrualDays = 0;
                decimal TotalAdjustment = 0;
                decimal TotalDays = 0;

                if (_leaveTypeId == 0 || _leaveTypeId == null) return 0;

                if (_untilDate == null)
                    _untilDate = DateTime.UtcNow;

                levTracker = await _context.LeaveTracker.OrderByDescending(o => o.TransDate).Include(o => o.LeaveType).Where(c => c.UserId == users.Id && c.IsOpeningBalance == true && c.LeaveType.Id == _leaveTypeId && c.TransDate <= _untilDate).FirstOrDefaultAsync();

                levType = levTracker?.LeaveType;

                if (levTracker == null || levTracker.LeaveType == null)
                {
                    levType = await _context.LeaveTypes.Where(l => l.Id == _leaveTypeId).FirstOrDefaultAsync();

                }


                DateTime NewJoinDate = users?.DateOfJoining == null ? DateTime.UtcNow.AddMonths(-1) : (DateTime)users.DateOfJoining;
                int totalJoinDays = Convert.ToDateTime(_untilDate).Subtract(NewJoinDate).Days;
                if (totalJoinDays < levType.TakeAfter)
                {
                    return 0;
                }

                if (levTracker != null && levTracker.IsOpeningBalance)
                {
                    _TotalOpeningDays = (decimal)levTracker.Days;
                    NewJoinDate = levTracker.TransDate;
                }

                int TotalWorkingDays = DateTime.UtcNow.Subtract(NewJoinDate).Days;
                float _totalPerYear = 0;
                decimal _totalPerDay = 0;


                _totalPerYear = levType.Days / levType.PayEvery;
                _totalPerDay = (decimal)_totalPerYear / 365;

                _TotalAccrualDays = TotalWorkingDays * _totalPerDay;

                List<LeaveTracker> LevTrckerList = new List<LeaveTracker>();

                TotalAdjustment = _context.LeaveTracker.Where(l => l.UserId == users.Id && l.LeaveTypeId == _leaveTypeId && l.TransDate >= NewJoinDate && l.IsOpeningBalance == false).Sum(d => d.Days);

                TotalDays = (decimal)_TotalAccrualDays + (decimal)TotalAdjustment;

                List<LeaveRequestModel> LevReqList = new List<LeaveRequestModel>();

                decimal TotalConsumption = 0;
                LevReqList = _context.LeaveRequests.Where(l => l.UserId == users.Id && l.LeaveTypeId == _leaveTypeId && l.FromDate >= NewJoinDate && l.Status == RequestStatus.Approved).ToList();
                foreach (var levReq in LevReqList)
                {
                    TotalConsumption += levReq.DeductedDays;
                }

                return Math.Round(_TotalOpeningDays + TotalDays - TotalConsumption, 2);
            }
            catch
            {
                return 0;
            }
        }

        public async Task<ResponseDTO> GetVacationBalance(int userId)
        {
            var users = await _context.Users.Where(c => c.Id == userId).FirstOrDefaultAsync();
            try
            {
                decimal _totalBalnce = 0;
                if (users != null && users.LeaveTypeId != null && users.LeaveTypeId != 0)
                    _totalBalnce = await this.GetVacationBalanceDays(users, (int)users.LeaveTypeId);
                //else
                //return ResponseDTO.Error("Please Compelete User Setup To Get Balance");
                var requests = new
                {
                    FullName = users?.GetFullName(),
                    JoinDate = users?.DateOfJoining?.ToString("yyyy-MM-dd"),
                    TotalDays = _totalBalnce,// DateTime.UtcNow.Year - NewJoinDate.Year - 1,
                    TotalAmount = 0//users.BaseSalary != 0 ? Math.Round((decimal)users.BaseSalary / 30 * _totalBalnce, 2) : 0,
                };
                return ResponseDTO.Succeeded(_data: requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> GetMainDashboard(int userId)
        {
            try
            {
                // Issue 1: Only select needed fields and use AsNoTracking for read-only operations
                var user = await _context.Users
                    .AsNoTracking()
                    .Include(c => c.LeaveRequests)
                    .Include(c => c.Schedules)
                        .ThenInclude(s => s.ScheduleLines)
                    .Where(c => c.Id == userId)
                    .FirstOrDefaultAsync();

                if (user == null)
                    return ResponseDTO.Error("User not found");

                //        // Issue 2: Execute multiple database queries in parallel
                //        var tasks = new List<Task>
                //{
                //    GetVacationBalanceDays(user, user.LeaveTypeId ?? 0),
                //    GetTodoListCount(userId),
                //    GetAttendanceCount(userId, DateTime.UtcNow)
                //};

                //await Task.WhenAll(tasks);
                var totalBalance = await GetVacationBalanceDays(user, user.LeaveTypeId ?? 0);// ((Task<decimal>)tasks[0]).Result;
                var countOfTodoList = await GetTodoListCount(userId);// ((Task<int>)tasks[1]).Result;
                var totalAttend = await GetAttendanceCount(userId, DateTime.UtcNow);// ((Task<int>)tasks[2]).Result;

                // Issue 3: Optimize date calculations
                var todayDate = DateTime.UtcNow;
                var startDate = new DateTime(todayDate.Year, todayDate.Month, 1);
                var newJoinDate = user.DateOfJoining ?? startDate;
                if (newJoinDate > startDate)
                    startDate = newJoinDate;

                int _VacationDays = user.LeaveRequests.Where(h => h.UserId == userId && h.Status == RequestStatus.Approved && h.FromDate <= todayDate && h.FromDate >= startDate).Count();

                int _holidy = await _context.Holidays.Where(h => h.Date <= todayDate && h.Date >= startDate).CountAsync();

                // Issue 4: Optimize weekend calculation
                var weekEndCount = await GetWeekendCount(user.Schedule, startDate, todayDate);

                var totalDays = (todayDate - newJoinDate).Days + 1;
                var missingAttend = (todayDate.Day - startDate.Day + 1) - totalAttend - weekEndCount - _VacationDays - _holidy;
                var totalServicePeriod = Math.Round((decimal)(totalDays / 365.0), 2);

                var requests = new
                {
                    TotalLeaveBalance = totalBalance,
                    TotalServicePeriod = totalServicePeriod,
                    TotalWorkList = countOfTodoList,
                    MissingAttend = missingAttend,
                };

                return ResponseDTO.Succeeded(_data: requests);
            }
            catch (Exception ex)
            {
                // Issue 5: Don't expose stack traces in production
                return ResponseDTO.Error("An error occurred while retrieving dashboard data");
                // Log the actual exception: _logger.LogError(ex, "Error in GetMainDashboard for user {UserId}", userId);
            }
        }

        // Extract methods for better organization and potential reuse
        private async Task<int> GetTodoListCount(int userId)
        {
            return await _context.TodoModel
                .AsNoTracking()
                .Where(o => o.UserId == userId && o.IsCompleted == false)
                .CountAsync();
        }

        private async Task<int> GetAttendanceCount(int userId, DateTime todayDate)
        {
            var startDate = new DateTime(todayDate.Year, todayDate.Month, 1);
            return await _context.Attendances
                .AsNoTracking()
                .Where(c => c.EmployeeId == userId && c.CheckInTime >= startDate)
                .CountAsync();
        }

        private async Task<int> GetWeekendCount(ScheduleModel schedule, DateTime startDate, DateTime endDate)
        {
            // If no schedule, return 0 weekends
            if (schedule?.ScheduleLines == null)
                return 0;

            return await Task.Run(() =>
            {
                var weekEndCount = 0;
                var checkDate = startDate;

                while (checkDate < endDate)
                {
                    if (SharedHelper.IsWeekOff(schedule, checkDate))
                        weekEndCount++;
                    checkDate = checkDate.AddDays(1);
                }
                return weekEndCount;
            });
        }

        public async Task<ResponseDTO> GetAnnouncement()
        {

            try
            {
                /* List<AnnouncementModel> announcementModels = new List<AnnouncementModel>();

                 var newAnnu = new AnnouncementModel
                 {
                     Title = "Announcement 1",
                     Description = "Announcement Test Test 2",
                     HasDetails = true,
                     PictureURL = "http://essapi.mzayasoft.com/Announcement/Meena_01.png"
                 };
                 announcementModels.Add(newAnnu);
                 newAnnu = new AnnouncementModel
                 {
                     Title = "Announcement 2",
                     Description = "Announcement Test Test 2",
                     HasDetails = false,
                     PictureURL = "http://essapi.mzayasoft.com/Announcement/Meena_02.png"
                 };
                 announcementModels.Add(newAnnu);*/

                var announcementModels = await _context.AnnouncementTbl.Where(a => a.IsActive == true).ToListAsync();
                return ResponseDTO.Succeeded(_data: announcementModels);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }
    }
}

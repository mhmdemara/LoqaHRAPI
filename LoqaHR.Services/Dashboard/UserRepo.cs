using LoqaHR.Core;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.Account;
using LoqaHR.Dtos.Result;
using LoqaHR.Dtos.User;
using LoqaHR.Services.ReviewBalances;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Dashboard
{
    public class UserRepo : IUser
    {
        private readonly AppDbContext _context;
        private readonly IReviewBalances _balance;
        private static List<UserModel> _cachedUsers;
        private static DateTime _lastLoaded;

        public UserRepo(AppDbContext context, IReviewBalances balance)
        {
            _context = context;
            _balance = balance;
        }
        public async Task<ResponseDTO> GetAllUsersDDL()
        {
            if (_cachedUsers == null || (DateTime.Now - _lastLoaded).TotalMinutes > 10)
            {
                _cachedUsers = await _context.Users
                    .AsNoTracking()
                    .Select(x => new UserModel
                    {
                        Id = x.Id,
                        Name = (x.UniqueId + " " + x.FirstName).Trim()
                    })
                    .ToListAsync();

                _lastLoaded = DateTime.Now;
            }


            return ResponseDTO.Succeeded(_data: _cachedUsers);
        }


        public async Task<ResponseDTO> GetHomeAPI()
        {
            try
            {
                var LeaveTypeModel = GetLeaveTypes().ToList();
                var BranchUsersModel = GetBranchUsers().ToList();

                var Data = new
                {
                    LeaveTypeChart = LeaveTypeModel,
                    BranchUsersChart = BranchUsersModel
                };
                return ResponseDTO.Succeeded(_data: Data);

            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Error {ex.Message} - {ex.InnerException?.Message}");
            }
        }

        private List<ChartDTO> GetBranchUsers()
        {
            var BankBalanceModel = (from o in _context.Branches.Include(u => u.UserBranches).ThenInclude(u => u.User)

                                    group o by o.Name into g
                                    select new ChartDTO
                                    {
                                        Key = g.Key,
                                        Value = g.FirstOrDefault().UserBranches.Count()
                                    }).ToList();

            return BankBalanceModel;
        }

        private List<ChartDTO> GetLeaveTypes()
        {
            var BankBalanceModel = (from o in _context.LeaveTypes.Include(b => b.LeaveRequest)

                                    group o by o.Name into g
                                    select new ChartDTO
                                    {
                                        Key = g.Key,
                                        Value = g.FirstOrDefault().LeaveRequest.Count()
                                    }).ToList();

            return BankBalanceModel;
        }
        public async Task<ResponseDTO> GetDashboardData(int userId)
        {
            var today = DateTime.Now;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            // sequential querying (safe)
            var user = await GetUserDataAsync(userId);
            if (user == null)
                return new ResponseDTO { Message = "Unable to load data" };

            var attendances = await GetMonthlyAttendancesAsync(userId, monthStart, monthEnd);
            var expenses = await GetMonthlyExpensesAsync(userId, monthStart, monthEnd);

            var dashboardResult = await ProcessDashboardData(user, attendances, expenses, today, monthStart, monthEnd);

            return new ResponseDTO { IsSuccess = true, Data = dashboardResult };

        }

        private async Task<AppUser?> GetUserDataAsync(int userId)
        {
            var UserData = await _context.Users
                .AsNoTracking()
                .Where(x => x.Id == userId)
                .Include(x => x.Schedules)
                .ThenInclude(s => s.ScheduleLines)
                .Include(u => u.UserBranches)
                .ThenInclude(u => u.Branch)
                .Select(x => new AppUser
                {
                    Id = x.Id,
                    LeaveTypeId = x.LeaveTypeId,
                    Schedules = x.Schedules.Select(s => new ScheduleModel
                    {
                        Id = s.Id,
                        ScheduleLines = s.ScheduleLines.Select(sl => new ScheduleLinesModel
                        {
                            Id = sl.Id,
                            DayOfWeekID = sl.DayOfWeekID,
                            IsOffDay = sl.IsOffDay,
                            StartTime = sl.StartTime,
                            EndTime = sl.EndTime
                        }).ToList()
                    }).ToList(),
                    UserBranches = x.UserBranches.Select(b => new UserBranchsModel
                    {
                        Id = b.BranchId,
                        //ShortName = b.Branch.ShortName,
                        CreatedAt = b.CreatedAt
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (UserData.Schedule == null)
            {
                List<ScheduleModel> newSchedule = new List<ScheduleModel>();
                var DefualtSchedule = _context.Schedules.Include(s => s.ScheduleLines).FirstOrDefault();
                newSchedule.Add(DefualtSchedule);
                UserData.Schedules = newSchedule;
            }
            return UserData;
        }

        private async Task<List<AttendanceModel>> GetMonthlyAttendancesAsync(int userId, DateTime monthStart, DateTime monthEnd)
        {
            return await _context.Attendances.AsNoTracking()
                .Where(x => x.EmployeeId == userId &&
                           x.CreatedAt >= monthStart &&
                           x.CreatedAt <= monthEnd)
                .Select(x => new AttendanceModel
                {
                    Id = x.Id,
                    CheckInTime = x.CheckInTime,
                    CheckOutTime = x.CheckOutTime,
                    CreatedAt = x.CreatedAt,
                    Trackings = x.Trackings.Select(t => new TrackingModel
                    {
                        Id = t.Id,
                        Latitude = t.Latitude,
                        Longitude = t.Longitude,
                        CreatedAt = t.CreatedAt
                    }).ToList()
                })
                .ToListAsync();
        }

        private async Task<List<ExpenseRequestModel>> GetMonthlyExpensesAsync(int userId, DateTime monthStart, DateTime monthEnd)
        {
            return await _context.ExpenseRequests
                .AsNoTracking()
                .Where(x => x.UserId == userId &&
                           x.CreatedAt >= monthStart &&
                           x.CreatedAt <= monthEnd)
                .Select(x => new ExpenseRequestModel
                {
                    Status = x.Status,
                    Amount = x.Amount,
                    ApprovedAmount = x.ApprovedAmount
                })
                .ToListAsync();
        }

        private async Task<GetDashboardResult> ProcessDashboardData(AppUser user, List<AttendanceModel> attendances,
            List<ExpenseRequestModel> expenses, DateTime today, DateTime monthStart, DateTime monthEnd)
        {
            var dates = new List<DateTime>();
            var startDate = new DateTime(today.Year, today.Month, 1);
            if (user.DateOfJoining > startDate)
                dates = SharedHelper.GetDates(user.DateOfJoining.Value.Day, user.DateOfJoining.Value.Month, user.DateOfJoining.Value.Year);
            else
                startDate = new DateTime(today.Year, today.Month, 1);
            var useschedule = user.Schedule;

            // var scheduleLinesByDay = useschedule?.ScheduleLines?
            //    .ToDictionary(sl => sl.DayOfWeekID) ?? new Dictionary<DayOfWeek, ScheduleLinesModel>();
            var scheduleLinesByDay = useschedule?.ScheduleLines?
    .GroupBy(sl => sl.DayOfWeekID)
    .ToDictionary(
        g => g.Key,
        g => g.First()
    )
    ?? new Dictionary<DayOfWeek, ScheduleLinesModel>();

            var scheduleLine = useschedule.ScheduleLines.FirstOrDefault(l => l.DayOfWeekID == today.DayOfWeek);
            //var attendanceByDate = attendances.ToDictionary(a => a.CreatedAt.Date);

            var attendanceByDate = attendances
                            .GroupBy(a => a.CreatedAt.Date)
                            .ToDictionary(
                                g => g.Key,
                                g => g.OrderByDescending(x => x.CreatedAt).First());

            var stats = await CalculateAttendanceStats(dates, scheduleLinesByDay, attendanceByDate, today, user.DateOfJoining ?? startDate);
            var vacationBalance = await CalculateVacationBalance(user);

            return new GetDashboardResult
            {
                ScheduleTime = $"{scheduleLine?.StartTime:hh\\:mm}-{scheduleLine?.EndTime:hh\\:mm}",
                ScheduleWeeks = CalculateScheduleWeeks(useschedule?.ScheduleLines),
                WeekOffDays = stats.WeeklyOffDays,
                PresentDays = stats.PresentDays,
                AbsentDays = stats.AbsentDays,
                HalfDays = stats.HalfDays,
                AvailableLeaveCount = Decimal.ToInt32(vacationBalance),
                Travelled = Math.Round(stats.TravelledDistance, 0),
                OnLeaveDays = 0,
                BranchName = user.UserBranches?.OrderByDescending(b => b.CreatedAt)
                            .FirstOrDefault()?.ShortName ?? "Not Assigned",
                Approved = expenses.Where(x => x.Status == RequestStatus.Approved && x.ApprovedAmount.HasValue)
                          .Sum(x => x.ApprovedAmount.Value),
                Pending = expenses.Where(x => x.Status == RequestStatus.Pending).Sum(x => x.Amount),
                Rejected = expenses.Where(x => x.Status == RequestStatus.Rejected).Sum(x => x.Amount)
            };
        }

        private async Task<(int WeeklyOffDays, int AbsentDays, int PresentDays, int HalfDays, double TravelledDistance)>
            CalculateAttendanceStats(List<DateTime> dates, Dictionary<DayOfWeek, ScheduleLinesModel> scheduleLines,
            Dictionary<DateTime, AttendanceModel> attendanceByDate, DateTime today, DateTime _StartDate)
        {
            //DateTime _monthStart = new DateTime(today.Year, today.Month , 1);
            try
            {
                DateTime _today = DateTime.Now;

                int _holidy = await _context.Holidays.Where(h => h.Date <= _today && h.Date >= _StartDate).CountAsync();
                int weeklyOffDays = 0, absentDays = 0, presentDays = 0, halfDays = 0;
                double travelledDistance = 0.0;

                foreach (var date in dates)
                {
                    if (date.Date > today.Date.AddDays(1)) break;

                    var hasScheduleLine = scheduleLines.TryGetValue(date.DayOfWeek, out var scdlLine);
                    var hasAttendance = attendanceByDate.TryGetValue(date.Date, out var attendance);

                    if (!hasAttendance)
                    {
                        if (!hasScheduleLine || scdlLine.IsOffDay)
                            weeklyOffDays++;
                        else
                            absentDays++;
                    }
                    else
                    {
                        presentDays++;
                        travelledDistance += await CalculateTravelledDistance(attendance);

                        if (hasScheduleLine)
                        {
                            if (attendance.CheckInTime.TimeOfDay > scdlLine.StartTime)
                                halfDays++; // Consider late check-in as half day

                            if (attendance.CheckOutTime.HasValue)
                            {
                                var shiftDuration = scdlLine.EndTime - scdlLine.StartTime;
                                var shiftTimeHalf = TimeSpan.FromHours(shiftDuration.TotalHours / 2);
                                var actualDuration = attendance.CheckOutTime.Value - attendance.CheckInTime;

                                if (actualDuration <= shiftTimeHalf)
                                    halfDays++;
                            }
                        }
                    }
                }

                return (weeklyOffDays, (absentDays - _holidy), presentDays, halfDays, travelledDistance);
            }
            catch
            {
                return (1, 0, 0, 0, 0);
            }
        }

        private async Task<double> CalculateTravelledDistance(AttendanceModel attendance)
        {
            if (attendance.Trackings?.Count < 2)
                return 0;

            var validTrackings = attendance.Trackings
                .Where(t => t.Latitude != 0 && t.Longitude != 0)
                .OrderBy(t => t.CreatedAt)
                .ToList();

            double totalDistance = 0;
            for (int i = 1; i < validTrackings.Count; i++)
            {
                var prev = validTrackings[i - 1];
                var curr = validTrackings[i];

                var distance = SharedHelper.DistanceBetweenPlaces(
                    (double)prev.Latitude, (double)prev.Longitude,
                    (double)curr.Latitude, (double)curr.Longitude);

                if (!double.IsNaN(distance))
                    totalDistance += distance;
            }

            return totalDistance;
        }

        private async Task<decimal> CalculateVacationBalance(AppUser user)
        {
            if (user?.LeaveTypeId == null)
                return 0;

            return await _balance.GetVacationBalanceDays(user, (int)user.LeaveTypeId);
        }

        private List<bool> CalculateScheduleWeeks(List<ScheduleLinesModel> scheduleLines)
        {
            if (scheduleLines == null)
                return new List<bool>();

            return scheduleLines
                .OrderBy(sl => sl.DayOfWeekID)
                .Select(sl => !sl.IsOffDay)
                .ToList();
        }

        public async Task<ResponseDTO> GetUserDataByID(int userId)
        {
            var user = await _context.Users
                 .Where(x => x.Id == userId).FirstOrDefaultAsync();
            if (user == null)
            {
                return new ResponseDTO
                {
                    Message = "Unable to load data"
                };
            }
            return new ResponseDTO
            {
                IsSuccess = true,
                Data = user,
            };

        }

        public async Task<ResponseDTO> UpdateAppColor(int userId, ColorRequest request)
        {
            var user = await _context.Users
                 .Where(x => x.Id == userId).FirstOrDefaultAsync();
            if (user == null)
            {
                return new ResponseDTO
                {
                    Message = "Unable to load data"
                };
            }
            user.PrimaryColor = request.PrimaryColor;
            user.SecondaryColor = request.SecondaryColor;

            _context.Update(user);
            await _context.SaveChangesAsync();
            return new ResponseDTO
            {
                IsSuccess = true,
                Data = user,
            };
        }
    }
}

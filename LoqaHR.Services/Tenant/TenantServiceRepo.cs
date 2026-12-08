using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Access.Tenant;
using LoqaHR.Dtos.Tenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Tenant
{
    public class TenantServiceRepo : ITenantService
    {
        private readonly AppDbContext _context;
        private readonly ITenant _tenant;
        private readonly ILogger<TenantServiceRepo> _logger;
        public TenantServiceRepo(AppDbContext context, ILogger<TenantServiceRepo> logger, ITenant tenant)
        {
            _context = context;
            _logger = logger;
            _tenant = tenant;
        }

        public async Task<ResponseDTO> CreateDefualtData(int userID, int TenantId)
        {
            try
            {
                _tenant.SetDefualtTenant(TenantId);
                await this.RequestesTypeData(TenantId, userID);
                await this.SeedBranchData(TenantId, userID);
                await this.SeedScheduleData(TenantId, userID);
                await this.SeedSettingsData(TenantId, userID);



                _tenant.ClearTenant();
                _tenant.SetDefualtTenant();

                return ResponseDTO.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "LoqaHR signup failed for");
                return ResponseDTO.Error("landing.signup.errors.generic");
            }
        }
        public async Task<int> CreateVacationTypeData(int userID, int TenantId)
        {
            var now = DateTime.Now;
            try
            {
                _tenant.SetDefualtTenant(TenantId);
                var _leaveType = await _context.LeaveTypes!.IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == TenantId).ToListAsync();
                if (!_leaveType.Any(c => c.ERPCode == "Annual"))
                {
                    // 1) Travel Type
                    var _TravelType = new LeaveTypeModel
                    {
                        Name = "General Leave",
                        CreatedAt = now,
                        UpdatedAt = now,
                        Days = 22,
                        PayEvery = 1,
                        TakeAfter = 30,
                        UpdatedBy = userID,
                        WorkingDaysOnly = false,
                        CreatedBy = userID,
                        TenantId = TenantId,
                        ERPCode = "Annual",
                        IsImgRequired = false
                    };
                    await _context.AddAsync(_TravelType);
                    await _context.SaveChangesAsync();
                    return _TravelType.Id;
                }
                else
                    return _leaveType?.FirstOrDefault()?.Id ?? 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "LoqaHR signup failed for");
                return 0;
            }
        }
        public async Task<ResponseDTO> Get()
        {

            try
            {
                var requests = await _context.Tenants!
                .Select(x => new TenantDto
                {
                    Description = x.Description,
                    LogURL = x.LogURL,
                    Name = x.Name,
                    NormalizedName = x.NormalizedName,
                    SupportEmail = "info@meena-health.com",
                    SupportPhone = "800201001"

                }).FirstOrDefaultAsync();

                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        #region Schedule Data
        public async Task SeedScheduleData(int tenantId, int userID)
        {

            if (!await _context.Schedules!.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
            {
                var now = DateTime.Now;
                var startTime = "09:00";
                var endTime = "18:00";

                string startDateTime = now.AddDays(-2).ToString("yyyy-MM-dd ") + startTime;
                string endDateTime = now.AddDays(15).ToString("yyyy-MM-dd ") + endTime;

                ScheduleModel schedule = new()
                {
                    Title = "HQ",
                    Description = "HQ schedule",
                    CreatedBy = userID,
                    EmployeeId = userID,
                    IsAutoCheckOutEnabled = false,
                    IsNightShift = false,
                    UpdatedBy = userID,
                    FromDate = now.Date,
                    ToDate = now.AddDays(365).Date,
                    Status = ScheduleStatus.Active,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    TenantId = tenantId,
                };
                List<ScheduleLinesModel> _scheduleList = new List<ScheduleLinesModel>();
                ScheduleLinesModel scheduleLines = new()
                {
                    DayOfWeekID = DayOfWeek.Sunday,
                    StartTime = new TimeSpan(9, 15, 0),
                    EndTime = new TimeSpan(16, 45, 0),
                    AutoCheckOutTime = new TimeSpan(11, 55, 0),
                    IsOffDay = false,
                    IsVirtualOffDay = false,
                    TenantId = tenantId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    GraceMinutes = 0,
                };
                _scheduleList.Add(scheduleLines);

                scheduleLines = new()
                {
                    DayOfWeekID = DayOfWeek.Monday,
                    StartTime = new TimeSpan(9, 15, 0),
                    EndTime = new TimeSpan(16, 45, 0),
                    AutoCheckOutTime = new TimeSpan(11, 55, 0),
                    IsOffDay = false,
                    IsVirtualOffDay = false,
                    TenantId = tenantId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    GraceMinutes = 0,
                };
                _scheduleList.Add(scheduleLines);
                scheduleLines = new()
                {
                    DayOfWeekID = DayOfWeek.Tuesday,
                    StartTime = new TimeSpan(9, 15, 0),
                    EndTime = new TimeSpan(16, 45, 0),
                    AutoCheckOutTime = new TimeSpan(11, 55, 0),
                    IsOffDay = false,
                    IsVirtualOffDay = false,
                    TenantId = tenantId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    GraceMinutes = 0,
                };
                _scheduleList.Add(scheduleLines);
                scheduleLines = new()
                {
                    DayOfWeekID = DayOfWeek.Wednesday,
                    StartTime = new TimeSpan(9, 15, 0),
                    EndTime = new TimeSpan(16, 45, 0),
                    AutoCheckOutTime = new TimeSpan(11, 55, 0),
                    IsOffDay = false,
                    IsVirtualOffDay = false,
                    TenantId = tenantId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    GraceMinutes = 0,
                };
                _scheduleList.Add(scheduleLines);
                scheduleLines = new()
                {
                    DayOfWeekID = DayOfWeek.Thursday,
                    StartTime = new TimeSpan(9, 15, 0),
                    EndTime = new TimeSpan(16, 45, 0),
                    AutoCheckOutTime = new TimeSpan(11, 55, 0),
                    IsOffDay = false,
                    IsVirtualOffDay = false,
                    TenantId = tenantId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    GraceMinutes = 0,
                };
                _scheduleList.Add(scheduleLines);
                scheduleLines = new()
                {
                    IsOffDay = true,
                    DayOfWeekID = DayOfWeek.Friday,
                    StartTime = new TimeSpan(9, 15, 0),
                    EndTime = new TimeSpan(16, 45, 0),
                    AutoCheckOutTime = new TimeSpan(11, 55, 0),
                    IsVirtualOffDay = false,
                    TenantId = tenantId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    GraceMinutes = 0,
                };
                _scheduleList.Add(scheduleLines);
                scheduleLines = new()
                {
                    IsOffDay = true,
                    DayOfWeekID = DayOfWeek.Saturday,
                    StartTime = new TimeSpan(9, 15, 0),
                    EndTime = new TimeSpan(16, 45, 0),
                    AutoCheckOutTime = new TimeSpan(11, 55, 0),
                    IsVirtualOffDay = true,
                    TenantId = tenantId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    GraceMinutes = 0,
                };
                _scheduleList.Add(scheduleLines);


                schedule.ScheduleLines = _scheduleList;
                await _context.Schedules.AddAsync(schedule);
                await _context.SaveChangesAsync();

            }
        }
        #endregion

        #region Branch Data
        public async Task SeedBranchData(int tenantId, int userID)
        {
            var now = DateTime.Now;

            if (!await _context.Branches!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
            {
                var ListUser = new List<UserBranchsModel>();
                // 1) Travel Type
                var _branchs = new BranchModel
                {
                    Name = "HQ",
                    ERPCode = "HQ",
                    ShortName = "HQ",
                    AllowedMeters = 250,
                    Latitude = 0,
                    Longitude = 0,
                    UpdatedBy = userID,
                    TenantId = tenantId,
                    CreatedBy = userID,
                    CreatedAt = now,
                    UpdatedAt = now,
                };
                var userBransh = new UserBranchsModel
                {
                    UserId = userID,
                    IsPrimary = true,
                    TenantId = tenantId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                };
                ListUser.Add(userBransh);


                _branchs.UserBranches = ListUser;


                await _context.AddAsync(_branchs);
                await _context.SaveChangesAsync();
            }
        }
        #endregion


        #region Settings
        public async Task SeedSettingsData(int tenantId, int userID)
        {
            var now = DateTime.Now;
            try
            {
                if (!await _context.AppSettings!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
                {
                    SettingsModel settings = new SettingsModel()
                    {
                        Country = "SAU",
                        PhoneCountryCode = "966",
                        Currency = "SAR",
                        CurrencySymbol = "SAR",
                        DistanceUnit = "Hal",
                        CreatedAt = now,
                        UpdatedAt = now,
                        TenantId = tenantId,
                        CenterLatitude = "18.418983770139405",
                        CenterLongitude = "49.67194361588897",
                        MapZoomLevel = 3,
                    };

                    await _context.AddAsync(settings);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {

            }
            try
            {
                if (!await _context.SASettings!.IgnoreQueryFilters().AsNoTracking().AnyAsync())//x => x.TenantId == tenantId))
                {
                    SASettingsModel saSettings = new SASettingsModel()
                    {
                        //Basic Settings
                        AppName = "Hala Meena",
                        AppVersion = "2.0.0",
                        Country = "SAU",
                        PhoneCountryCode = "+966",
                        Currency = "SAR",
                        CurrencySymbol = "$",

                        //AppSettings
                        MAppVersion = "2.0.0",
                        MLocationUpdateIntervalType = "s",
                        MLocationUpdateInterval = 5,
                        MPrivacyPolicyLink = "https://privacypolicy.link",
                        ApiBaseUrl = "http://192.168.0.190:44317/",
                        CreatedBy = userID,
                        UpdatedBy = userID,
                        //Paypal
                        PaypalMode = PaypalModeEnum.Sandbox,
                        PaypalClientId = "123456789",
                        PaypalClientSecret = "Secret",

                        //Dashbaord
                        ExpenseDocumentPath = string.Empty,
                        LeaveDocumentPath = string.Empty,
                        PaySlipPath = string.Empty,

                        //SMS
                        TwilioAccountSid = string.Empty,
                        TwilioAuthToken = string.Empty,
                        TwilioFromNumber = string.Empty,
                        TwilioStatus = false,

                        //Dashboard
                        OfflineCheckTime = 1,
                        OfflineCheckTimeType = "minutes",

                        CreatedAt = now,
                        UpdatedAt = now,
                    };

                    await _context.SASettings.AddAsync(saSettings);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {

            }
        }
        #endregion
        #region Request Type
        public async Task RequestesTypeData(int tenantId, int userID)
        {
            var now = DateTime.Now;

            //HRMCertificateTypeModel>? HRMCertificateType
            //BranchModel> Branches
            //UserBranchsModel> UserBranches

            if (!await _context.LeaveTypes!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
            {
                List<LeaveTypeModel> leaveTypes = new List<LeaveTypeModel>
                    {
                    new LeaveTypeModel {
                            Name = "UnPaid",
                            CreatedAt = now,
                            UpdatedAt = now,
                            Days=20,
                            PayEvery = 1,
                            TakeAfter= 30,
                            UpdatedBy =userID,
                            WorkingDaysOnly = false,
                            CreatedBy = userID,
                            TenantId = tenantId,
                            ERPCode = "UnPaid",
                            IsImgRequired = false
                        },
                        new LeaveTypeModel{
                            Name = "Sick Leave",
                            CreatedAt = now,
                            UpdatedAt = now,
                            Days=30,
                            PayEvery = 1,
                            TakeAfter= 30,
                            UpdatedBy =userID,
                            WorkingDaysOnly = false,
                            CreatedBy = userID,
                            TenantId = tenantId,
                            ERPCode = "Sick",
                            IsImgRequired = true
                        }
                    };

                await _context.AddRangeAsync(leaveTypes);
                await _context.SaveChangesAsync();
            }
            if (!await _context.TravelType!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
            {
                // 1) Travel Type
                var _TravelType = new TravelTypeModel
                {
                    TravelToERPCode = "Internal",
                    TravelTo = "Internal",
                    TenantId = tenantId,
                    CreatedBy = userID,
                    CreatedAt = now,
                    UpdatedAt = now,
                };
                await _context.AddAsync(_TravelType);
                await _context.SaveChangesAsync();
            }

            if (!await _context.Teams!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
            {
                var team = new TeamModel
                {
                    Name = "Default Team " + tenantId,
                    Description = "Default Team Group " + tenantId,
                    Status = TeamStatus.Active,
                    TenantId = tenantId,
                    IsChatEnabled = false,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                await _context.AddAsync(team);
                await _context.SaveChangesAsync();
            }
            if (!await _context.PermissionType!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
            {
                var team = new PermissionTypeModel
                {
                    Name = "General",
                    MaxPerMonth = 10,
                    MaxPerRequest = new TimeSpan(9, 15, 0),
                    MaxPerYear = 100,
                    TenantId = tenantId,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                await _context.AddAsync(team);
                await _context.SaveChangesAsync();
            }

            if (!await _context.ResignationType!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
            {
                var team = new ResignationTypeModel
                {
                    Name = "End Of Contract",
                    TenantId = tenantId,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                await _context.AddAsync(team);
                await _context.SaveChangesAsync();
            }

            if (!await _context.TrainingType!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
            {
                var team = new TrainingTypeModel
                {
                    Name = "General",
                    TenantId = tenantId,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                await _context.AddAsync(team);
                await _context.SaveChangesAsync();
            }

            if (!await _context.LetterType!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
            {
                var team = new LetterTypeModel
                {
                    Name = "General",
                    TenantId = tenantId,
                    CreatedBy = userID,
                    UpdatedBy = userID,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                await _context.AddAsync(team);
                await _context.SaveChangesAsync();
            }

            if (!await _context.ExpenseTypes!.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.TenantId == tenantId))
            {
                // 1) Travel Type
                List<ExpenseTypeModel> expenseTypes = new List<ExpenseTypeModel>
                                {
                                    new ExpenseTypeModel
                                    {
                                        Name = "Food",
                                        IsImgRequired = true,
                                        CreatedAt = now,
                                        UpdatedAt = now,
                                         TenantId = tenantId,
                                    },

                                    new ExpenseTypeModel
                                    {
                                        Name = "Other",
                                        IsImgRequired = false,
                                        CreatedAt = now,
                                        UpdatedAt = now,
                                          TenantId = tenantId
                                    }
                                };

                await _context.AddRangeAsync(expenseTypes);
                await _context.SaveChangesAsync();
            }
        }
        #endregion

    }
}

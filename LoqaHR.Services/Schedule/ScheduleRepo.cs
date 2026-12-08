using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Dtos.API_Dtos.Notification;
using LoqaHR.Access.Dtos.API_Dtos.Schedule;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Tenant;
using LoqaHR.Dtos.Schedule;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.Workflow;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace LoqaHR.Services.Schedule
{
    public class ScheduleRepo : IScheduleManager
    {
        public const string RotationManaged = "This schedule comes from a shift rotation: change it from Shift rotations / Shift assignments";

        private readonly AppDbContext _db;
        //private readonly IMapper _mapper;

        public ScheduleRepo(AppDbContext db)//, IMapper mapper)
        {
            _db = db;
            // _mapper = mapper;
        }

        public async Task<ScheduleModel> AddSeederSchedule(ScheduleModel data)
        {
            await _db.AddAsync(data);
            await _db.SaveChangesAsync();
            return data;
        }

        public async Task<ResponseDTO> CreateSchedule(CreateScheduleRequest data)
        {
            ScheduleModel schedule = new()
            {
                Title = data.Title,
                Description = data.Description,
                EmployeeId = data.EmployeeId,
                IsNightShift = data.IsNightShift,
                IsAutoCheckOutEnabled = data.IsAutoCheckOutEnabled,
                Status = ScheduleStatus.Active,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            List<ScheduleLinesModel> _scheduleList = new List<ScheduleLinesModel>();

            foreach (var item in data.ScheduleLines)
            {
                ScheduleLinesModel scheduleLines = new()
                {
                    DayOfWeekID = item.DayOfWeekID,
                    ScheduleId = item.ScheduleId,
                    StartTime = item.StartTime,
                    EndTime = item.EndTime,
                    AutoCheckOutTime = item.AutoCheckOutTime,
                    IsOffDay = item.IsOffDay,
                    FlexMinutes = Math.Clamp(item.FlexMinutes ?? 0, 0, 240)
                };
                _scheduleList.Add(scheduleLines);
            }

            schedule.ScheduleLines = _scheduleList;
            await _db.AddAsync(schedule);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(_data: data);
        }

        public async Task<ScheduleDto> GetScheduleById(int? scheduleId)
        {
            var scheduleData = _db.Schedules
                .Where(x => x.Id == scheduleId)
                .Include(i => i.Employee)
                .AsNoTracking()
                .FirstOrDefault();

            ScheduleDto result = new ScheduleDto
            {
                EmployeeId = scheduleData.EmployeeId,
                EndDate = scheduleData.ToDate,
                Id = scheduleData.Id,
                IsNightShift = scheduleData.IsNightShift ?? false,
                MultiAttend = scheduleData.MultiAttend,
                ScheduleLines = scheduleData.ScheduleLines?.Select(nln => new ScheduleLinesDto
                {
                    DayOfWeekID = nln.DayOfWeekID,
                    EndTime = nln.EndTime,
                    Id = nln.Id,
                    IsOffDay = nln.IsOffDay,
                    IsVirtualOffDay = nln.IsVirtualOffDay,
                    ScheduleId = nln.ScheduleId,
                    StartTime = nln.StartTime,
                    FlexMinutes = nln.FlexMinutes
                }).ToList(),
                StartDate = scheduleData.FromDate,
                Status = scheduleData.Status,
                //WeekOff = scheduleData.,
                WorkerName = scheduleData.WorkerName,
                //CreatedOn = scheduleData.CreatedAt.ToString("yyyy-MM-dd"),
                Description = scheduleData.Description,
                Title = scheduleData.Title,
            };

            //_mapper.Map<ScheduleDto>(scheduleData);

            return result;
        }

        public async Task<ResponseDTO> GetScheduleDetailsById(int? scheduleId)
        {
            var scheduleData = _db.Schedules.Include(i => i.ScheduleLines).Include(i => i.Employee)
                .Where(x => x.Id == scheduleId)
                .AsNoTracking()
                .FirstOrDefault();
            return ResponseDTO.Succeeded(_data: scheduleData);
        }
        public async Task<ScheduleDto> GetUserScheduleForDate(int UserId, DateTime? RequestDate = null)
        {
            if (RequestDate == null)
                RequestDate = DateTime.Now.Date;

            var userData = await _db.Schedules
                .Where(x => x.Id == UserId && x.FromDate <= RequestDate && x.ToDate > RequestDate)
                .Include(x => x.ScheduleLines)
                .Include(s => s.Employee)
                .Select(x => new ScheduleDto
                {
                    Id = x.Id,
                    EmployeeId = x.EmployeeId,
                    IsNightShift = x.IsNightShift ?? false,
                    Title = x.Title,
                    Status = x.Status,
                    ScheduleLines = x.ScheduleLines.Select(xl => new ScheduleLinesDto
                    {
                        DayOfWeekID = xl.DayOfWeekID,
                        EndTime = xl.EndTime,
                        Id = xl.Id,
                        //IsNightShift = x.IsNightShift,
                        IsOffDay = xl.IsOffDay,
                        IsVirtualOffDay = xl.IsVirtualOffDay,
                        ScheduleId = xl.ScheduleId,
                        StartTime = xl.StartTime,
                        FlexMinutes = xl.FlexMinutes,

                    }).ToList()
                })
                .AsNoTracking()
                .FirstOrDefaultAsync();

            return userData;
        }
        public async Task<ResponseDTO> GetSchedules(ShiftFilter _serch)
        {
            // weeks generated from a shift rotation are managed from the rotation screens
            var newSchedule = _db.Schedules.Include(u => u.Employee).ThenInclude(e => e.Team).Include(i => i.ScheduleLines)
                .Where(s => s.ShiftAssignmentId == null)
                .AsQueryable();

            if (_serch.ManagerId != null && _serch.ManagerId != 0)
                newSchedule = newSchedule.Where(l => l.Employee.ParentId == _serch.ManagerId);

            if (_serch.TeamManagerId != null && _serch.TeamManagerId != 0)
            {
                // var 
                newSchedule = newSchedule.Where(l => l.Employee != null && l.Employee.Team != null && l.Employee.Team.TeamManagerID == _serch.TeamManagerId);
            }

            if (_serch != null)
            {
                if (!string.IsNullOrEmpty(_serch.SearchProperty))
                    newSchedule = newSchedule.Where(s =>
                     (s.Description != null && s.Description.ToLower().Contains(_serch.SearchProperty.ToLower()))
                        || (s.Employee != null && s.Employee.FirstName != null && s.Employee.FirstName.ToLower().Contains(_serch.SearchProperty.ToLower()))
                        || (s.Employee != null && s.Employee.LastName != null && s.Employee.LastName.ToLower().Contains(_serch.SearchProperty.ToLower()))
                        || (s.Employee != null && s.Employee.UniqueId != null && s.Employee.UniqueId.ToLower().Contains(_serch.SearchProperty.ToLower()))
                        || (s.Employee != null && s.Employee.UserName.ToLower().Contains(_serch.SearchProperty.ToLower()))
                        || (s.Employee != null && s.Employee.Email.ToLower().Contains(_serch.SearchProperty.ToLower()))
                        );
            }

            int totalRecoreds = await newSchedule.CountAsync();

            int pageSize = _serch?.PageSize ?? 100;
            int pageIndex = _serch?.PageIndex ?? 1;
            newSchedule = newSchedule.Skip((pageIndex - 1) * pageSize).Take(pageSize);

            var schedule = await newSchedule.AsNoTracking()
                .Select(x => new ScheduleVMDto
                {
                    Id = x.Id,
                    Title = x.Title,
                    WorkerName = x.Employee.EmplyeeName ?? "",
                    Description = x.Description,
                    MultiAttend = x.MultiAttend,
                    IsNightShift = x.IsNightShift ?? false,
                    Status = x.Status,
                }).ToListAsync();

            var _result = ResponseDTO.SuccessPaginatedRes(data: schedule, totalRecoreds, _serch.PageIndex, _serch.PageSize);
            return _result;
        }

        public async Task<ScheduleDto> GetUserSchedule(int UserId)
        {
            //if (RequestDate == null)
            DateTime RequestDate = DateTime.Now.Date;

            var userData = await _db.Schedules
            .Where(x => x.EmployeeId == UserId && x.FromDate <= RequestDate && x.ToDate > RequestDate)
            .Include(x => x.ScheduleLines)
                .Include(s => s.Employee)
                .Select(x => new ScheduleDto
                {
                    Id = x.Id,
                    EmployeeId = x.EmployeeId,
                    WorkerName = x.Employee.EmplyeeName ?? "",
                    IsNightShift = x.IsNightShift ?? false,
                    Title = x.Title,
                    Status = x.Status,
                    ScheduleLines = x.ScheduleLines.Select(xl => new ScheduleLinesDto
                    {
                        DayOfWeekID = xl.DayOfWeekID,
                        EndTime = xl.EndTime,
                        Id = xl.Id,
                        //IsNightShift = x.IsNightShift,
                        IsOffDay = xl.IsOffDay,
                        IsVirtualOffDay = xl.IsVirtualOffDay,
                        ScheduleId = xl.ScheduleId,
                        StartTime = xl.StartTime,
                        FlexMinutes = xl.FlexMinutes,

                    }).ToList()
                })
                .AsNoTracking()
                .FirstOrDefaultAsync();

            return userData;
        }

        public async Task<ResponseDTO> UpdateRequest(int id, UpdateScheduleRequest model)
        {
            try
            {
                var schedule = await _db.Schedules
                .Include(s => s.ScheduleLines)
                .FirstOrDefaultAsync(s => s.Id == id);

                if (schedule == null)
                    throw new Exception("Schedule not found");
                if (schedule.ShiftAssignmentId != null)
                    return ResponseDTO.Error(RotationManaged);

                // 1️⃣ Update master fields
                schedule.Title = model.Title;
                schedule.Description = model.Description;
                schedule.EmployeeId = model.EmployeeId;
                schedule.IsNightShift = model.IsNightShift;
                schedule.IsAutoCheckOutEnabled = model.IsAutoCheckOutEnabled;

                // 2️⃣ Handle ScheduleLines
                foreach (var line in model.ScheduleLines)
                {
                    if (line.Id == 0 || line.Id == null)
                    {
                        // ➕ NEW LINE
                        schedule.ScheduleLines.Add(new ScheduleLinesModel
                        {
                            DayOfWeekID = line.DayOfWeekID,
                            ScheduleId = id,
                            IsOffDay = line.IsOffDay,
                            StartTime = line.StartTime,
                            EndTime = line.EndTime,
                            AutoCheckOutTime = line.AutoCheckOutTime,
                            FlexMinutes = Math.Clamp(line.FlexMinutes ?? 0, 0, 240)
                        });
                    }
                    else
                    {
                        var timeSpn = new TimeSpan(0, 0, 0);
                        // ✏️ UPDATE EXISTING
                        var existingLine = schedule.ScheduleLines.FirstOrDefault(l => l.Id == line.Id);

                        if (existingLine != null)
                        {
                            existingLine.DayOfWeekID = line.DayOfWeekID;
                            existingLine.IsOffDay = line.IsOffDay;
                            existingLine.StartTime = line.StartTime;// ?? timeSpn;
                            existingLine.EndTime = line.EndTime;
                            existingLine.AutoCheckOutTime = line.AutoCheckOutTime;
                            if (line.FlexMinutes.HasValue) existingLine.FlexMinutes = Math.Clamp(line.FlexMinutes.Value, 0, 240);
                        }
                    }
                }

                // 3️⃣ Remove deleted lines
                var incomingIds = model.ScheduleLines
                    .Where(x => x.Id != 0)
                    .Select(x => x.Id)
                    .ToList();

                var linesToRemove = schedule.ScheduleLines
                    .Where(l => l.Id > 0 && !incomingIds.Contains(l.Id))
                    .ToList();

                _db.ScheduleLines.RemoveRange(linesToRemove);
                _db.Update(schedule);
                await _db.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: schedule);
            }
            catch
            {
                return ResponseDTO.Error("Error");
            }
        }

        public async Task<ResponseDTO> CreateDefualtSchedule(AppUser userData)
        {
            try
            {
                ScheduleModel schedule = new()
                {
                    Title = userData.UniqueId,
                    Description = userData.FirstName,
                    EmployeeId = userData.Id,
                    IsAutoCheckOutEnabled = false,
                    Status = ScheduleStatus.Active,
                    TenantId = (int)userData.TenantId,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                List<ScheduleLinesModel> _scheduleList = new List<ScheduleLinesModel>();


                foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
                {
                    ScheduleLinesModel scheduleLines = new()
                    {
                        DayOfWeekID = day,
                        StartTime = new TimeSpan(9, 15, 0),
                        EndTime = new TimeSpan(17, 15, 0),
                        GraceMinutes = 0,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = userData.Id,
                        TenantId = (int)userData.TenantId,
                        IsVirtualOffDay = false,
                        AutoCheckOutTime = new TimeSpan(0),
                        IsOffDay = (day == DayOfWeek.Friday || day == DayOfWeek.Saturday) ? true : false
                    };
                    _scheduleList.Add(scheduleLines);
                }

                schedule.ScheduleLines = _scheduleList;
                await _db.AddAsync(schedule);
                await _db.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: schedule);
            }
            catch
            {
                return ResponseDTO.Error("Error");
            }
        }
    }
}

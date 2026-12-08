using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace LoqaHR.Services.Attendance
{
    /// <summary>Overtime and on-call requests (one day, one time range), approved through the workflow.</summary>
    public interface IOvertimeRequestService
    {
        Task<ResponseDTO> GetMine(int userId);
        Task<ResponseDTO> GetAll(int? userId, RequestStatus? status, OvertimeKind? kind, string? from, string? to);
        Task<ResponseDTO> GetById(int id, int currentUserId, bool isHr);
        Task<ResponseDTO> Create(CreateOvertimeRequest dto);
        Task<ResponseDTO> Cancel(int id, int currentUserId, bool isHr);
    }

    public class OvertimeRequestService : IOvertimeRequestService
    {
        private const string Ok = "Done";
        private const int MinMinutes = 15;
        private const int MaxMinutes = 16 * 60;

        private readonly AppDbContext _db;
        private readonly IAuthentication _auth;
        private readonly IWorkflowEngineService _workflow;
        private readonly WorkCalendar _calendar;
        private readonly IConfiguration _config;

        public OvertimeRequestService(AppDbContext db, IAuthentication auth, IWorkflowEngineService workflow, WorkCalendar calendar, IConfiguration config)
        {
            _db = db;
            _auth = auth;
            _workflow = workflow;
            _calendar = calendar;
            _config = config;
        }

        public async Task<ResponseDTO> GetMine(int userId)
        {
            var rows = await _db.OvertimeRequests.AsNoTracking().Where(o => o.UserId == userId).OrderByDescending(o => o.Id).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToDtos(rows));
        }

        public async Task<ResponseDTO> GetAll(int? userId, RequestStatus? status, OvertimeKind? kind, string? from, string? to)
        {
            var q = _db.OvertimeRequests.AsNoTracking().AsQueryable();
            if (userId.HasValue) q = q.Where(o => o.UserId == userId);
            if (status.HasValue) q = q.Where(o => o.Status == status);
            if (kind.HasValue) q = q.Where(o => o.Kind == kind);
            var f = TimeRequestHelpers.ParseDate(from);
            var t = TimeRequestHelpers.ParseDate(to);
            if (f.HasValue) q = q.Where(o => o.WorkDate >= f);
            if (t.HasValue) q = q.Where(o => o.WorkDate <= t);
            var rows = await q.OrderByDescending(o => o.Id).Take(2000).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToDtos(rows));
        }

        public async Task<ResponseDTO> GetById(int id, int currentUserId, bool isHr)
        {
            var row = await _db.OvertimeRequests.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
            if (row == null || (!isHr && row.UserId != currentUserId)) return ResponseDTO.Error("Request not found");
            var dto = (await ToDtos(new List<OvertimeRequestModel> { row }))[0];
            if (row.WorkDate.Date <= DateTime.Now.Date)
                dto.WorkedOutsideScheduleMinutes = await _calendar.WorkedOutsideScheduleAsync(row.UserId, row.WorkDate);
            return ResponseDTO.Succeeded(Ok, dto);
        }

        public async Task<ResponseDTO> Create(CreateOvertimeRequest dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var (createdBy, requesterId, allowed) = _auth.CheckRequester(dto.UserId);
            if (!allowed) return ResponseDTO.Error("Cannot submit a request on behalf of this user.");

            var errors = new List<string>();
            var date = TimeRequestHelpers.ParseDate(dto.WorkDate);
            var fromTime = TimeRequestHelpers.ParseTime(dto.FromTime);
            var toTime = TimeRequestHelpers.ParseTime(dto.ToTime);
            var reason = (dto.Reason ?? "").Trim();
            var today = DateTime.Now.Date;
            var maxPast = TimeRequestHelpers.ConfigInt(_config, "Attendance:OvertimeMaxPastDays", 30);
            var maxAhead = TimeRequestHelpers.ConfigInt(_config, "Attendance:OvertimeMaxAheadDays", 60);

            if (!Enum.IsDefined(dto.Kind)) errors.Add("Type is not valid");
            if (date == null) errors.Add("Date is required (yyyy-MM-dd)");
            else if (date < today.AddDays(-maxPast)) errors.Add($"Requests are accepted for the last {maxPast} days only");
            else if (date > today.AddDays(maxAhead)) errors.Add($"Requests are accepted up to {maxAhead} days ahead");
            if (fromTime == null) errors.Add("From time is required (HH:mm)");
            if (toTime == null) errors.Add("To time is required (HH:mm)");

            var minutes = 0;
            if (fromTime.HasValue && toTime.HasValue)
            {
                if (toTime <= fromTime && !dto.EndsNextDay)
                    errors.Add("The end must be after the start (or mark it as the next day)");
                else
                {
                    var end = dto.EndsNextDay ? toTime.Value.Add(TimeSpan.FromDays(1)) : toTime.Value;
                    minutes = (int)(end - fromTime.Value).TotalMinutes;
                    if (minutes < MinMinutes) errors.Add($"The duration must be at least {MinMinutes} minutes");
                    else if (minutes > MaxMinutes) errors.Add($"The duration can't be more than {MaxMinutes / 60} hours");
                }
            }
            if (reason.Length == 0) errors.Add("Reason is required");
            else if (reason.Length > 300) errors.Add("Reason can't be longer than 300 characters");
            if (errors.Count > 0) return Fail(errors);

            var day = date!.Value;
            var locked = await TimeRequestHelpers.MonthLockedAsync(_db, requesterId, day);
            if (locked != null) return ResponseDTO.Error(locked);

            // no overlap with another pending / approved request of the same person
            var start = day.Add(fromTime!.Value);
            var finish = start.AddMinutes(minutes);
            var others = await _db.OvertimeRequests.AsNoTracking()
                .Where(o => o.UserId == requesterId && o.WorkDate >= day.AddDays(-1) && o.WorkDate <= day.AddDays(1)
                            && (o.Status == RequestStatus.Pending || o.Status == RequestStatus.Approved))
                .Select(o => new { o.WorkDate, o.FromTime, o.PlannedMinutes })
                .ToListAsync();
            if (others.Any(o =>
                {
                    var oStart = o.WorkDate.Date.Add(o.FromTime);
                    return oStart < finish && oStart.AddMinutes(o.PlannedMinutes) > start;
                }))
                return ResponseDTO.Error("This time overlaps another overtime request");

            var entity = new OvertimeRequestModel
            {
                UserId = requesterId,
                Kind = dto.Kind,
                WorkDate = day,
                FromTime = fromTime.Value,
                ToTime = toTime!.Value,
                EndsNextDay = dto.EndsNextDay && toTime <= fromTime,
                PlannedMinutes = minutes,
                Reason = reason,
                Status = RequestStatus.Pending,
                CreatedBy = createdBy,
                UpdatedBy = createdBy,
            };
            _db.OvertimeRequests.Add(entity);
            await _db.SaveChangesAsync();

            await _workflow.StartWorkflowAsync(WorkFlowTypeName.OvertimeRequests, entity.Id, requesterId, null);
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> Cancel(int id, int currentUserId, bool isHr)
        {
            var entity = await _db.OvertimeRequests.FirstOrDefaultAsync(o => o.Id == id);
            if (entity == null || (!isHr && entity.UserId != currentUserId)) return ResponseDTO.Error("Request not found");
            if (entity.Status != RequestStatus.Pending) return ResponseDTO.Error("Only pending requests can be cancelled");

            var res = await _workflow.CancelWorkflowAsync(WorkFlowTypeName.OvertimeRequests, id, currentUserId, "Cancelled by the requester");
            if (!res.IsSuccess)
            {
                entity.Status = RequestStatus.Cancelled;
                await _db.SaveChangesAsync();
            }
            return ResponseDTO.Succeeded("Cancelled");
        }

        private static ResponseDTO Fail(List<string> errors) =>
            ResponseDTO.ErrorData(errors.Count == 1 ? errors[0] : "Validation failed", errors);

        private async Task<List<OvertimeRequestDto>> ToDtos(List<OvertimeRequestModel> rows)
        {
            var ids = rows.Select(r => r.UserId).Distinct().ToList();
            var people = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName })
                .ToDictionaryAsync(u => u.Id);
            return rows.Select(r =>
            {
                people.TryGetValue(r.UserId, out var p);
                return new OvertimeRequestDto
                {
                    Id = r.Id,
                    UserId = r.UserId,
                    WorkerCode = p?.UniqueId,
                    WorkerName = p?.Name.Trim(),
                    Kind = r.Kind,
                    WorkDate = r.WorkDate,
                    FromTime = TimeRequestHelpers.Hm(r.FromTime),
                    ToTime = TimeRequestHelpers.Hm(r.ToTime),
                    EndsNextDay = r.EndsNextDay,
                    PlannedMinutes = r.PlannedMinutes,
                    ApprovedMinutes = r.ApprovedMinutes,
                    Duration = TimeRequestHelpers.Duration(r.ApprovedMinutes ?? r.PlannedMinutes),
                    Reason = r.Reason,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt,
                };
            }).ToList();
        }
    }
}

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
    /// <summary>Punch corrections: missing / wrong check-in or check-out of one day, approved through the workflow.</summary>
    public interface IAttendanceCorrectionService
    {
        Task<ResponseDTO> GetMine(int userId);
        Task<ResponseDTO> GetAll(int? userId, RequestStatus? status, string? from, string? to);
        Task<ResponseDTO> GetById(int id, int currentUserId, bool isHr);
        Task<ResponseDTO> Create(CreateAttendanceCorrection dto);
        Task<ResponseDTO> Cancel(int id, int currentUserId, bool isHr);
    }

    public class AttendanceCorrectionService : IAttendanceCorrectionService
    {
        private const string Ok = "Done";
        private readonly AppDbContext _db;
        private readonly IAuthentication _auth;
        private readonly IWorkflowEngineService _workflow;
        private readonly IConfiguration _config;

        public AttendanceCorrectionService(AppDbContext db, IAuthentication auth, IWorkflowEngineService workflow, IConfiguration config)
        {
            _db = db;
            _auth = auth;
            _workflow = workflow;
            _config = config;
        }

        public async Task<ResponseDTO> GetMine(int userId)
        {
            var rows = await Query().Where(c => c.UserId == userId).OrderByDescending(c => c.Id).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToDtos(rows));
        }

        public async Task<ResponseDTO> GetAll(int? userId, RequestStatus? status, string? from, string? to)
        {
            var q = Query();
            if (userId.HasValue) q = q.Where(c => c.UserId == userId);
            if (status.HasValue) q = q.Where(c => c.Status == status);
            var f = TimeRequestHelpers.ParseDate(from);
            var t = TimeRequestHelpers.ParseDate(to);
            if (f.HasValue) q = q.Where(c => c.AttendanceDate >= f);
            if (t.HasValue) q = q.Where(c => c.AttendanceDate <= t);
            var rows = await q.OrderByDescending(c => c.Id).Take(2000).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToDtos(rows));
        }

        public async Task<ResponseDTO> GetById(int id, int currentUserId, bool isHr)
        {
            var row = await Query().FirstOrDefaultAsync(c => c.Id == id);
            if (row == null || (!isHr && row.UserId != currentUserId)) return ResponseDTO.Error("Request not found");
            return ResponseDTO.Succeeded(Ok, (await ToDtos(new List<AttendanceCorrectionRequestModel> { row }))[0]);
        }

        public async Task<ResponseDTO> Create(CreateAttendanceCorrection dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var (createdBy, requesterId, allowed) = _auth.CheckRequester(dto.UserId);
            if (!allowed) return ResponseDTO.Error("Cannot submit a request on behalf of this user.");

            var errors = new List<string>();
            var date = TimeRequestHelpers.ParseDate(dto.AttendanceDate);
            var checkIn = TimeRequestHelpers.ParseTime(dto.CheckIn);
            var checkOut = TimeRequestHelpers.ParseTime(dto.CheckOut);
            var reason = (dto.Reason ?? "").Trim();
            var today = DateTime.Now.Date;
            var maxDays = TimeRequestHelpers.ConfigInt(_config, "Attendance:CorrectionMaxDays", 30);

            if (date == null) errors.Add("Date is required (yyyy-MM-dd)");
            else if (date > today) errors.Add("The date can't be in the future");
            else if (date < today.AddDays(-maxDays)) errors.Add($"Corrections are accepted for the last {maxDays} days only");
            if (!string.IsNullOrWhiteSpace(dto.CheckIn) && checkIn == null) errors.Add("Check-in time is not valid (HH:mm)");
            if (!string.IsNullOrWhiteSpace(dto.CheckOut) && checkOut == null) errors.Add("Check-out time is not valid (HH:mm)");
            if (checkIn == null && checkOut == null && errors.Count == 0) errors.Add("Enter the check-in time, the check-out time or both");
            if (checkIn.HasValue && checkOut.HasValue && !dto.CheckOutNextDay && checkOut <= checkIn)
                errors.Add("The check-out must be after the check-in (or mark it as the next day)");
            if (reason.Length == 0) errors.Add("Reason is required");
            else if (reason.Length > 300) errors.Add("Reason can't be longer than 300 characters");
            if (errors.Count > 0) return Fail(errors);

            var day = date!.Value;
            var locked = await TimeRequestHelpers.MonthLockedAsync(_db, requesterId, day);
            if (locked != null) return ResponseDTO.Error(locked);
            if (await _db.AttendanceCorrections.AnyAsync(c => c.UserId == requesterId && c.AttendanceDate == day && c.Status == RequestStatus.Pending))
                return ResponseDTO.Error($"There is already a pending correction for {day:yyyy-MM-dd}");

            var next = day.AddDays(1);
            var record = await _db.Attendances!.AsNoTracking()
                .Where(a => a.EmployeeId == requesterId && a.CheckInTime >= day && a.CheckInTime < next)
                .OrderBy(a => a.CheckOutTime == null ? 0 : 1).ThenBy(a => a.CheckInTime)
                .FirstOrDefaultAsync();

            if (record == null && checkIn == null)
                return ResponseDTO.Error("No check-in is recorded on this day: enter the check-in time too");
            if (record != null)
            {
                var sameIn = checkIn == null || record.CheckInTime.TimeOfDay.Hours * 60 + record.CheckInTime.TimeOfDay.Minutes == (int)checkIn.Value.TotalMinutes;
                var sameOut = checkOut == null || (record.CheckOutTime.HasValue
                    && record.CheckOutTime.Value.Date == (dto.CheckOutNextDay ? next : day)
                    && (int)record.CheckOutTime.Value.TimeOfDay.TotalMinutes == (int)checkOut.Value.TotalMinutes);
                if (sameIn && sameOut) return ResponseDTO.Error("These times are already recorded: nothing to correct");
            }

            var entity = new AttendanceCorrectionRequestModel
            {
                UserId = requesterId,
                AttendanceDate = day,
                CheckIn = checkIn,
                CheckOut = checkOut,
                CheckOutNextDay = checkOut.HasValue && dto.CheckOutNextDay,
                Reason = reason,
                AttendanceId = record?.Id,
                OriginalCheckIn = record?.CheckInTime,
                OriginalCheckOut = record?.CheckOutTime,
                Status = RequestStatus.Pending,
                CreatedBy = createdBy,
                UpdatedBy = createdBy,
            };
            _db.AttendanceCorrections.Add(entity);
            await _db.SaveChangesAsync();

            await _workflow.StartWorkflowAsync(WorkFlowTypeName.AttendanceCorrections, entity.Id, requesterId, null);
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> Cancel(int id, int currentUserId, bool isHr)
        {
            var entity = await _db.AttendanceCorrections.FirstOrDefaultAsync(c => c.Id == id);
            if (entity == null || (!isHr && entity.UserId != currentUserId)) return ResponseDTO.Error("Request not found");
            if (entity.Status != RequestStatus.Pending) return ResponseDTO.Error("Only pending requests can be cancelled");

            var res = await _workflow.CancelWorkflowAsync(WorkFlowTypeName.AttendanceCorrections, id, currentUserId, "Cancelled by the requester");
            if (!res.IsSuccess)
            {
                // no workflow (e.g. it failed to start): cancel the request itself
                entity.Status = RequestStatus.Cancelled;
                await _db.SaveChangesAsync();
            }
            return ResponseDTO.Succeeded("Cancelled");
        }

        // ------------------------------------------------------------------ helpers

        private IQueryable<AttendanceCorrectionRequestModel> Query() => _db.AttendanceCorrections.AsNoTracking();

        private static ResponseDTO Fail(List<string> errors) =>
            ResponseDTO.ErrorData(errors.Count == 1 ? errors[0] : "Validation failed", errors);

        private async Task<List<AttendanceCorrectionDto>> ToDtos(List<AttendanceCorrectionRequestModel> rows)
        {
            var ids = rows.Select(r => r.UserId).Distinct().ToList();
            var people = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName })
                .ToDictionaryAsync(u => u.Id);
            return rows.Select(r =>
            {
                people.TryGetValue(r.UserId, out var p);
                return new AttendanceCorrectionDto
                {
                    Id = r.Id,
                    UserId = r.UserId,
                    WorkerCode = p?.UniqueId,
                    WorkerName = p?.Name.Trim(),
                    AttendanceDate = r.AttendanceDate,
                    CheckIn = r.CheckIn.HasValue ? TimeRequestHelpers.Hm(r.CheckIn) : null,
                    CheckOut = r.CheckOut.HasValue ? TimeRequestHelpers.Hm(r.CheckOut) : null,
                    CheckOutNextDay = r.CheckOutNextDay,
                    OriginalCheckIn = r.OriginalCheckIn?.ToString("HH:mm"),
                    OriginalCheckOut = r.OriginalCheckOut?.ToString("HH:mm"),
                    Reason = r.Reason,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt,
                    ApprovedOn = r.ApprovedOn,
                };
            }).ToList();
        }
    }
}

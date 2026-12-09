using System.Text.RegularExpressions;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Services.Settings;

namespace LoqaHR.Services.Attendance
{
    /// <summary>
    /// Shift templates, rotations (repeating cycles of shifts / days off), assignments of employees to rotations,
    /// and the roster view.
    ///
    /// A rotation is turned into week-long ScheduleModel rows (FromDate / ToDate, ShiftAssignmentId), so check-in,
    /// the attendance reports and the timesheets use it without any change: for a day, a dated schedule that covers it
    /// wins over the employee's default (undated) schedule. Schedules are generated up to
    /// the company setting Attendance.RotationHorizonDays ahead (42) and a daily job keeps extending them.
    /// </summary>
    public interface IShiftRotationService
    {
        Task<ResponseDTO> GetTemplates();
        Task<ResponseDTO> SaveTemplate(SaveShiftTemplate dto);
        Task<ResponseDTO> DeleteTemplate(int id);

        Task<ResponseDTO> GetRotations();
        Task<ResponseDTO> SaveRotation(SaveShiftRotation dto);
        Task<ResponseDTO> DeleteRotation(int id);

        Task<ResponseDTO> GetAssignments(int? rotationId, int? userId, bool activeOnly);
        Task<ResponseDTO> SaveAssignment(SaveShiftAssignment dto, int currentUserId);
        Task<ResponseDTO> EndAssignment(int id, string? endDate, int currentUserId);
        Task<ResponseDTO> DeleteAssignment(int id, int currentUserId);

        Task<ResponseDTO> GetRoster(int currentUserId, bool isHr, string? from, string? to, string? departmentCode, int? rotationId);

        /// <summary>Extends the schedules of the current company's active assignments (daily job). Returns how many were extended.</summary>
        Task<int> ExtendAllAsync();
    }

    public class ShiftRotationService : IShiftRotationService
    {
        private const string Ok = "Done";
        private const int MaxCycleDays = 56;
        private static readonly Regex ColorRx = new("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

        private readonly AppDbContext _db;
        private readonly ITenantSettings _settings;

        public ShiftRotationService(AppDbContext db, ITenantSettings settings)
        {
            _db = db;
            _settings = settings;
        }

        private int HorizonDays => _settings.Current.Int(TenantSettingsCatalog.Keys.RotationHorizonDays);

        // ================================================================== templates

        public async Task<ResponseDTO> GetTemplates()
        {
            var used = await _db.ShiftRotationDays.Where(d => d.ShiftTemplateId != null)
                .GroupBy(d => d.ShiftTemplateId!.Value)
                .Select(g => new { Id = g.Key, Rotations = g.Select(x => x.RotationId).Distinct().Count() })
                .ToDictionaryAsync(x => x.Id, x => x.Rotations);
            var rows = await _db.ShiftTemplates.AsNoTracking().OrderBy(t => t.StartTime).ThenBy(t => t.Name).ToListAsync();
            return ResponseDTO.Succeeded(Ok, rows.Select(t => ToDto(t, used.TryGetValue(t.Id, out var n) ? n : 0)).ToList());
        }

        public async Task<ResponseDTO> SaveTemplate(SaveShiftTemplate dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var errors = new List<string>();
            var name = (dto.Name ?? "").Trim();
            var code = string.IsNullOrWhiteSpace(dto.Code) ? null : dto.Code.Trim().ToUpperInvariant();
            var start = TimeRequestHelpers.ParseTime(dto.StartTime);
            var end = TimeRequestHelpers.ParseTime(dto.EndTime);
            var auto = string.IsNullOrWhiteSpace(dto.AutoCheckOutTime) ? null : TimeRequestHelpers.ParseTime(dto.AutoCheckOutTime);

            if (name.Length == 0) errors.Add("Name is required");
            else if (name.Length > 100) errors.Add("Name can't be longer than 100 characters");
            if (code != null && code.Length > 20) errors.Add("Code can't be longer than 20 characters");
            if (start == null) errors.Add("Start time is required (HH:mm)");
            if (end == null) errors.Add("End time is required (HH:mm)");
            if (start.HasValue && end.HasValue && start == end) errors.Add("Start and end can't be the same time");
            if (dto.GraceMinutes is < 0 or > 180) errors.Add("Grace minutes must be between 0 and 180");
            if (dto.FlexMinutes is < 0 or > 240) errors.Add("Flexible minutes must be between 0 and 240");
            if (!string.IsNullOrWhiteSpace(dto.AutoCheckOutTime) && auto == null) errors.Add("Auto check-out time is not valid (HH:mm)");
            if (!string.IsNullOrWhiteSpace(dto.Color) && !ColorRx.IsMatch(dto.Color.Trim())) errors.Add("Color must be like #1E88E5");
            if (errors.Count > 0) return Fail(errors);

            var id = dto.Id ?? 0;
            if (await _db.ShiftTemplates.AnyAsync(t => t.Id != id && t.Name == name))
                return ResponseDTO.Error("A shift with this name already exists");
            if (code != null && await _db.ShiftTemplates.AnyAsync(t => t.Id != id && t.Code == code))
                return ResponseDTO.Error("A shift with this code already exists");

            ShiftTemplateModel entity;
            if (id == 0)
            {
                entity = new ShiftTemplateModel();
                _db.ShiftTemplates.Add(entity);
            }
            else
            {
                var found = await _db.ShiftTemplates.FirstOrDefaultAsync(t => t.Id == id);
                if (found == null) return ResponseDTO.Error("Shift not found");
                entity = found;
            }
            entity.Name = name;
            entity.Code = code;
            entity.StartTime = start!.Value;
            entity.EndTime = end!.Value;
            entity.GraceMinutes = dto.GraceMinutes;
            entity.FlexMinutes = dto.FlexMinutes;
            entity.AutoCheckOutTime = auto;
            entity.Color = string.IsNullOrWhiteSpace(dto.Color) ? null : dto.Color.Trim();
            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();

            // future rotation weeks follow the new times
            if (id != 0)
            {
                var rotationIds = await _db.ShiftRotationDays.Where(d => d.ShiftTemplateId == id).Select(d => d.RotationId).Distinct().ToListAsync();
                await RegenerateRotationsAsync(rotationIds);
            }
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> DeleteTemplate(int id)
        {
            var entity = await _db.ShiftTemplates.FirstOrDefaultAsync(t => t.Id == id);
            if (entity == null) return ResponseDTO.Error("Shift not found");
            if (await _db.ShiftRotationDays.AnyAsync(d => d.ShiftTemplateId == id))
                return ResponseDTO.Error("This shift is used in a rotation: remove it from the rotation or deactivate it");
            _db.ShiftTemplates.Remove(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== rotations

        public async Task<ResponseDTO> GetRotations()
        {
            var rotations = await _db.ShiftRotations.AsNoTracking().Include(r => r.Days).OrderBy(r => r.Name).ToListAsync();
            var templates = await _db.ShiftTemplates.AsNoTracking().ToDictionaryAsync(t => t.Id);
            var today = DateTime.Now.Date;
            var active = await _db.ShiftAssignments
                .Where(a => a.IsActive && (a.EndDate == null || a.EndDate >= today))
                .GroupBy(a => a.RotationId).Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            var list = rotations.Select(r =>
            {
                var days = Enumerable.Range(0, r.CycleDays)
                    .Select(i => r.Days.FirstOrDefault(d => d.DayIndex == i)?.ShiftTemplateId)
                    .ToList();
                return new ShiftRotationDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                    CycleDays = r.CycleDays,
                    IsActive = r.IsActive,
                    Days = days,
                    WorkingDays = days.Count(d => d.HasValue),
                    Pattern = string.Join(" ", days.Select(d => d.HasValue && templates.TryGetValue(d.Value, out var t)
                        ? (t.Code ?? t.Name.Substring(0, 1).ToUpperInvariant())
                        : "-")),
                    ActiveAssignments = active.TryGetValue(r.Id, out var n) ? n : 0,
                };
            }).ToList();
            return ResponseDTO.Succeeded(Ok, list);
        }

        public async Task<ResponseDTO> SaveRotation(SaveShiftRotation dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var errors = new List<string>();
            var name = (dto.Name ?? "").Trim();
            var days = dto.Days ?? new List<int?>();
            if (name.Length == 0) errors.Add("Name is required");
            else if (name.Length > 100) errors.Add("Name can't be longer than 100 characters");
            if ((dto.Description ?? "").Length > 300) errors.Add("Description can't be longer than 300 characters");
            if (dto.CycleDays < 1 || dto.CycleDays > MaxCycleDays) errors.Add($"The cycle must be between 1 and {MaxCycleDays} days");
            else if (days.Count != dto.CycleDays) errors.Add("Set a shift or a day off for every day of the cycle");
            else if (days.All(d => d == null)) errors.Add("The rotation needs at least one working day");

            var templateIds = days.Where(d => d.HasValue).Select(d => d!.Value).Distinct().ToList();
            var templates = await _db.ShiftTemplates.Where(t => templateIds.Contains(t.Id)).Select(t => new { t.Id, t.IsActive }).ToListAsync();
            if (templates.Count != templateIds.Count) errors.Add("A selected shift does not exist");
            else if (templates.Any(t => !t.IsActive)) errors.Add("A selected shift is inactive");
            if (errors.Count > 0) return Fail(errors);

            var id = dto.Id ?? 0;
            if (await _db.ShiftRotations.AnyAsync(r => r.Id != id && r.Name == name))
                return ResponseDTO.Error("A rotation with this name already exists");

            ShiftRotationModel entity;
            if (id == 0)
            {
                entity = new ShiftRotationModel();
                _db.ShiftRotations.Add(entity);
            }
            else
            {
                var found = await _db.ShiftRotations.Include(r => r.Days).FirstOrDefaultAsync(r => r.Id == id);
                if (found == null) return ResponseDTO.Error("Rotation not found");
                entity = found;
                if (entity.CycleDays != dto.CycleDays && await _db.ShiftAssignments.AnyAsync(a => a.RotationId == id && a.IsActive))
                    return ResponseDTO.Error("Employees are on this rotation: the cycle length can't change. Create a new rotation instead");
            }
            entity.Name = name;
            entity.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            entity.CycleDays = dto.CycleDays;
            entity.IsActive = dto.IsActive;
            // update the days in place (unique per rotation + day index)
            for (var i = 0; i < days.Count; i++)
            {
                var day = entity.Days.FirstOrDefault(d => d.DayIndex == i);
                if (day == null) entity.Days.Add(new ShiftRotationDayModel { DayIndex = i, ShiftTemplateId = days[i] });
                else day.ShiftTemplateId = days[i];
            }
            foreach (var extra in entity.Days.Where(d => d.DayIndex >= days.Count).ToList())
            {
                entity.Days.Remove(extra);
                _db.ShiftRotationDays.Remove(extra);
            }
            await _db.SaveChangesAsync();

            if (id != 0) await RegenerateRotationsAsync(new List<int> { id });
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> DeleteRotation(int id)
        {
            var entity = await _db.ShiftRotations.Include(r => r.Days).FirstOrDefaultAsync(r => r.Id == id);
            if (entity == null) return ResponseDTO.Error("Rotation not found");
            if (await _db.ShiftAssignments.AnyAsync(a => a.RotationId == id))
                return ResponseDTO.Error("Employees were assigned to this rotation: deactivate it instead");
            _db.ShiftRotations.Remove(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== assignments

        public async Task<ResponseDTO> GetAssignments(int? rotationId, int? userId, bool activeOnly)
        {
            var today = DateTime.Now.Date;
            var q = _db.ShiftAssignments.AsNoTracking().AsQueryable();
            if (rotationId.HasValue) q = q.Where(a => a.RotationId == rotationId);
            if (userId.HasValue) q = q.Where(a => a.UserId == userId);
            if (activeOnly) q = q.Where(a => a.IsActive && (a.EndDate == null || a.EndDate >= today));

            var rows = await q.OrderByDescending(a => a.StartDate).Take(3000).ToListAsync();
            var userIds = rows.Select(r => r.UserId).Distinct().ToList();
            var people = await _db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName, u.DepartmentCode })
                .ToDictionaryAsync(u => u.Id);
            var rotations = await _db.ShiftRotations.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name);

            return ResponseDTO.Succeeded(Ok, rows.Select(a =>
            {
                people.TryGetValue(a.UserId, out var p);
                return new ShiftAssignmentDto
                {
                    Id = a.Id,
                    UserId = a.UserId,
                    WorkerCode = p?.UniqueId,
                    WorkerName = p?.Name.Trim(),
                    DepartmentCode = p?.DepartmentCode,
                    RotationId = a.RotationId,
                    RotationName = rotations.TryGetValue(a.RotationId, out var rn) ? rn : null,
                    StartDate = a.StartDate,
                    EndDate = a.EndDate,
                    StartDay = a.StartDayIndex + 1,
                    GeneratedUntil = a.GeneratedUntil,
                    IsActive = a.IsActive && (a.EndDate == null || a.EndDate >= today),
                };
            }).ToList());
        }

        public async Task<ResponseDTO> SaveAssignment(SaveShiftAssignment dto, int currentUserId)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var errors = new List<string>();
            var userIds = (dto.UserIds ?? new()).Distinct().ToList();
            var start = TimeRequestHelpers.ParseDate(dto.StartDate);
            var end = string.IsNullOrWhiteSpace(dto.EndDate) ? null : TimeRequestHelpers.ParseDate(dto.EndDate);
            var rotation = await _db.ShiftRotations.AsNoTracking().FirstOrDefaultAsync(r => r.Id == dto.RotationId);
            var today = DateTime.Now.Date;

            if (userIds.Count == 0) errors.Add("Select at least one employee");
            if (dto.Id.HasValue && userIds.Count > 1) errors.Add("An assignment is for one employee");
            if (rotation == null) errors.Add("Rotation not found");
            else if (!rotation.IsActive) errors.Add("The rotation is inactive");
            if (start == null) errors.Add("Start date is required (yyyy-MM-dd)");
            else if (start < today.AddDays(-_settings.Current.Int(TenantSettingsCatalog.Keys.RotationMaxBackDays)))
                errors.Add("The start date is too far in the past");
            if (!string.IsNullOrWhiteSpace(dto.EndDate) && end == null) errors.Add("End date is not valid (yyyy-MM-dd)");
            if (start.HasValue && end.HasValue && end < start) errors.Add("The end date must be on or after the start date");
            if (rotation != null && (dto.StartDay < 1 || dto.StartDay > rotation.CycleDays))
                errors.Add($"The start day must be between 1 and {rotation.CycleDays}");
            if (errors.Count > 0) return Fail(errors);

            var users = await _db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id) && u.Status == UserStatus.Active)
                .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName }).ToListAsync();
            if (users.Count != userIds.Count) return ResponseDTO.Error("An employee was not found or is inactive");

            // no two assignments of the same employee on the same day
            var ownId = dto.Id ?? 0;
            var maxDate = DateTime.MaxValue.Date;
            var clashes = await _db.ShiftAssignments.AsNoTracking()
                .Where(a => a.Id != ownId && a.IsActive && userIds.Contains(a.UserId)
                            && a.StartDate <= (end ?? maxDate) && (a.EndDate == null || a.EndDate >= start))
                .Select(a => a.UserId).Distinct().ToListAsync();
            if (clashes.Count > 0)
            {
                var names = users.Where(u => clashes.Contains(u.Id)).Select(u => u.Name.Trim()).ToList();
                return ResponseDTO.ErrorData("These employees already have a rotation in this period: end it first", names);
            }

            // hand-made dated schedules (not from a rotation) in the same days would compete with the rotation
            var manual = await _db.Schedules!.AsNoTracking()
                .Where(s => userIds.Contains(s.EmployeeId) && s.ShiftAssignmentId == null && s.Status == ScheduleStatus.Active
                            && s.ToDate > s.FromDate && s.FromDate <= (end ?? maxDate) && s.ToDate > start)
                .Select(s => new { s.EmployeeId, s.Title, s.FromDate, s.ToDate })
                .ToListAsync();
            if (manual.Count > 0)
            {
                var list = manual.Select(m =>
                    $"{users.First(u => u.Id == m.EmployeeId).Name.Trim()}: {m.Title} ({m.FromDate:yyyy-MM-dd} - {m.ToDate.AddDays(-1):yyyy-MM-dd})").ToList();
                return ResponseDTO.ErrorData("These employees have a dated schedule in this period: end it or start the rotation after it", list);
            }

            var changed = new List<ShiftAssignmentModel>();
            if (ownId == 0)
            {
                foreach (var uid in userIds)
                {
                    var a = new ShiftAssignmentModel
                    {
                        UserId = uid,
                        RotationId = rotation!.Id,
                        StartDate = start!.Value,
                        EndDate = end,
                        StartDayIndex = dto.StartDay - 1,
                        IsActive = true,
                        CreatedBy = currentUserId,
                        UpdatedBy = currentUserId,
                    };
                    _db.ShiftAssignments.Add(a);
                    changed.Add(a);
                }
                await _db.SaveChangesAsync();
                foreach (var a in changed) await GenerateAsync(a, a.StartDate, replaceFrom: a.StartDate);
            }
            else
            {
                var a = await _db.ShiftAssignments.FirstOrDefaultAsync(x => x.Id == ownId);
                if (a == null) return ResponseDTO.Error("Assignment not found");
                if (a.UserId != userIds[0]) return ResponseDTO.Error("The employee of an assignment can't change: end it and create a new one");
                var oldStart = a.StartDate;
                a.RotationId = rotation!.Id;
                a.StartDate = start!.Value;
                a.EndDate = end;
                a.StartDayIndex = dto.StartDay - 1;
                a.IsActive = true;
                a.UpdatedBy = currentUserId;
                await _db.SaveChangesAsync();
                // the past stays as it was (it may be in an approved timesheet), unless the change is before today
                var from = Max(today, Min(oldStart, a.StartDate));
                await GenerateAsync(a, from, replaceFrom: from);
                changed.Add(a);
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, changed.Select(a => a.Id).ToList());
        }

        public async Task<ResponseDTO> EndAssignment(int id, string? endDate, int currentUserId)
        {
            var a = await _db.ShiftAssignments.FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return ResponseDTO.Error("Assignment not found");
            var end = TimeRequestHelpers.ParseDate(endDate) ?? DateTime.Now.Date;
            if (end < a.StartDate) return ResponseDTO.Error("The end date must be on or after the start date");
            a.EndDate = end;
            a.UpdatedBy = currentUserId;
            await _db.SaveChangesAsync();
            await GenerateAsync(a, end.AddDays(1), replaceFrom: end.AddDays(1));
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Ended");
        }

        /// <summary>Removes the assignment and its schedules from today on (past weeks stay for the timesheets).</summary>
        public async Task<ResponseDTO> DeleteAssignment(int id, int currentUserId)
        {
            var a = await _db.ShiftAssignments.FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return ResponseDTO.Error("Assignment not found");
            var today = DateTime.Now.Date;
            if (a.StartDate < today)
            {
                // it already ran: keep the history, stop it yesterday
                a.EndDate = Min(a.EndDate ?? today.AddDays(-1), today.AddDays(-1));
                a.UpdatedBy = currentUserId;
                await RemoveSchedulesAsync(a.Id, today);
                a.GeneratedUntil = today;
            }
            else
            {
                await RemoveSchedulesAsync(a.Id, DateTime.MinValue);
                _db.ShiftAssignments.Remove(a);
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== roster

        public async Task<ResponseDTO> GetRoster(int currentUserId, bool isHr, string? from, string? to, string? departmentCode, int? rotationId)
        {
            var f = TimeRequestHelpers.ParseDate(from) ?? DateTime.Now.Date;
            var t = TimeRequestHelpers.ParseDate(to) ?? f.AddDays(13);
            if (t < f) return ResponseDTO.Error("The end date must be on or after the start date");
            if ((t - f).TotalDays > 62) return ResponseDTO.Error("Show at most 62 days at a time");

            var users = _db.Users.AsNoTracking().Where(u => u.Status == UserStatus.Active);
            if (!isHr) users = users.Where(u => u.ParentId == currentUserId || u.Id == currentUserId);
            if (!string.IsNullOrWhiteSpace(departmentCode)) users = users.Where(u => u.DepartmentCode == departmentCode);
            if (rotationId.HasValue)
            {
                var onRotation = _db.ShiftAssignments.Where(a => a.RotationId == rotationId && a.IsActive && a.StartDate <= t && (a.EndDate == null || a.EndDate >= f))
                    .Select(a => a.UserId);
                users = users.Where(u => onRotation.Contains(u.Id));
            }
            var people = await users.OrderBy(u => u.FirstName).ThenBy(u => u.LastName).Take(500)
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName, u.DepartmentCode })
                .ToListAsync();
            var ids = people.Select(p => p.Id).ToList();

            var schedules = await _db.Schedules!.AsNoTracking().Include(s => s.ScheduleLines)
                .Where(s => ids.Contains(s.EmployeeId) && s.Status == ScheduleStatus.Active)
                .ToListAsync();
            var templates = await _db.ShiftTemplates.AsNoTracking().ToDictionaryAsync(x => x.Id);
            var assignments = await _db.ShiftAssignments.AsNoTracking()
                .Where(a => ids.Contains(a.UserId) && a.IsActive && a.StartDate <= t && (a.EndDate == null || a.EndDate >= f))
                .Select(a => new { a.UserId, a.RotationId, a.StartDate })
                .ToListAsync();
            var rotationNames = await _db.ShiftRotations.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name);

            var rows = new List<RosterRowDto>();
            foreach (var p in people)
            {
                var mine = schedules.Where(s => s.EmployeeId == p.Id).ToList();
                var a = assignments.Where(x => x.UserId == p.Id).OrderByDescending(x => x.StartDate).FirstOrDefault();
                var row = new RosterRowDto
                {
                    UserId = p.Id,
                    WorkerCode = p.UniqueId,
                    WorkerName = p.Name.Trim(),
                    DepartmentCode = p.DepartmentCode,
                    RotationName = a != null && rotationNames.TryGetValue(a.RotationId, out var rn) ? rn : null,
                };
                for (var d = f; d <= t; d = d.AddDays(1))
                {
                    var s = WorkCalendar.PickSchedule(mine, d);
                    var lines = s?.ScheduleLines?.Where(l => l.DayOfWeekID == d.DayOfWeek).OrderBy(l => l.StartTime).ToList() ?? new();
                    var work = lines.Where(l => !l.IsOffDay && !l.IsVirtualOffDay).ToList();
                    var cell = new RosterCellDto { Date = d, FromRotation = s?.ShiftAssignmentId != null, IsOff = work.Count == 0 };
                    if (work.Count > 0)
                    {
                        cell.Shift = string.Join(", ", work.Select(l => $"{TimeRequestHelpers.Hm(l.StartTime)}-{TimeRequestHelpers.Hm(l.EndTime)}"));
                        cell.IsNight = work.Any(l => l.EndTime <= l.StartTime);
                        var tid = work[0].ShiftTemplateId;
                        if (tid.HasValue && templates.TryGetValue(tid.Value, out var tpl))
                        {
                            cell.Code = tpl.Code ?? tpl.Name;
                            cell.Color = tpl.Color;
                        }
                    }
                    row.Days.Add(cell);
                }
                rows.Add(row);
            }
            return ResponseDTO.Succeeded(Ok, rows);
        }

        // ================================================================== generation

        public async Task<int> ExtendAllAsync()
        {
            var today = DateTime.Now.Date;
            var until = today.AddDays(HorizonDays);
            // extend when less than a week is left
            var threshold = until.AddDays(-7);
            var due = await _db.ShiftAssignments
                .Where(a => a.IsActive && (a.EndDate == null || a.EndDate >= today)
                            && (a.GeneratedUntil == null || a.GeneratedUntil < threshold))
                .ToListAsync();
            foreach (var a in due)
            {
                var from = Max(a.GeneratedUntil ?? a.StartDate, a.StartDate);
                await GenerateAsync(a, from, replaceFrom: from);
            }
            await _db.SaveChangesAsync();
            return due.Count;
        }

        /// <summary>Regenerates from today the assignments of these rotations (after a rotation or a shift changed).</summary>
        private async Task RegenerateRotationsAsync(List<int> rotationIds)
        {
            if (rotationIds.Count == 0) return;
            var today = DateTime.Now.Date;
            var list = await _db.ShiftAssignments
                .Where(a => rotationIds.Contains(a.RotationId) && a.IsActive && (a.EndDate == null || a.EndDate >= today))
                .ToListAsync();
            foreach (var a in list)
            {
                var from = Max(today, a.StartDate);
                await GenerateAsync(a, from, replaceFrom: from);
            }
            await _db.SaveChangesAsync();
        }

        /// <summary>
        /// Replaces the schedules of <paramref name="a"/> from <paramref name="replaceFrom"/> on, then writes week-long
        /// schedules from <paramref name="from"/> up to the horizon (or the end date). Does not save.
        /// </summary>
        private async Task GenerateAsync(ShiftAssignmentModel a, DateTime from, DateTime replaceFrom)
        {
            await RemoveSchedulesAsync(a.Id, replaceFrom);

            var today = DateTime.Now.Date;
            var horizon = Max(today, a.StartDate).AddDays(HorizonDays);
            var untilExclusive = a.EndDate.HasValue ? Min(a.EndDate.Value.AddDays(1), horizon) : horizon;
            from = Max(from.Date, a.StartDate.Date);
            if (!a.IsActive || from >= untilExclusive)
            {
                a.GeneratedUntil = Max(a.GeneratedUntil ?? from, from);
                return;
            }

            var rotation = await _db.ShiftRotations.AsNoTracking().Include(r => r.Days)
                .FirstOrDefaultAsync(r => r.Id == a.RotationId);
            if (rotation == null || rotation.CycleDays < 1) return;
            var templateIds = rotation.Days.Where(d => d.ShiftTemplateId.HasValue).Select(d => d.ShiftTemplateId!.Value).ToList();
            var templates = await _db.ShiftTemplates.AsNoTracking().Where(t => templateIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id);

            for (var weekStart = from; weekStart < untilExclusive; weekStart = weekStart.AddDays(7))
            {
                var weekEnd = Min(weekStart.AddDays(7), untilExclusive);
                var schedule = new ScheduleModel
                {
                    TenantId = a.TenantId,
                    Title = rotation.Name.Length > 100 ? rotation.Name[..100] : rotation.Name,
                    Description = $"Rotation {weekStart:yyyy-MM-dd}",
                    EmployeeId = a.UserId,
                    FromDate = weekStart,
                    ToDate = weekEnd,           // exclusive, as AppUser.Schedule reads it
                    Status = ScheduleStatus.Active,
                    ShiftAssignmentId = a.Id,
                    CreatedBy = a.UpdatedBy ?? a.CreatedBy,
                    ScheduleLines = new List<ScheduleLinesModel>(),
                };
                for (var d = weekStart; d < weekEnd; d = d.AddDays(1))
                {
                    var index = Mod((int)(d - a.StartDate.Date).TotalDays + a.StartDayIndex, rotation.CycleDays);
                    var templateId = rotation.Days.FirstOrDefault(x => x.DayIndex == index)?.ShiftTemplateId;
                    if (templateId.HasValue && templates.TryGetValue(templateId.Value, out var t))
                    {
                        schedule.ScheduleLines.Add(new ScheduleLinesModel
                        {
                            TenantId = a.TenantId,
                            DayOfWeekID = d.DayOfWeek,
                            StartTime = t.StartTime,
                            EndTime = t.EndTime,
                            GraceMinutes = t.GraceMinutes,
                            FlexMinutes = t.FlexMinutes,
                            AutoCheckOutTime = t.AutoCheckOutTime,
                            ShiftTemplateId = t.Id,
                        });
                    }
                    else
                    {
                        schedule.ScheduleLines.Add(new ScheduleLinesModel
                        {
                            TenantId = a.TenantId,
                            DayOfWeekID = d.DayOfWeek,
                            IsOffDay = true,
                        });
                    }
                }
                var work = schedule.ScheduleLines.Where(l => !l.IsOffDay).ToList();
                schedule.IsNightShift = work.Any(l => l.EndTime <= l.StartTime);
                schedule.IsAutoCheckOutEnabled = work.Any(l => l.AutoCheckOutTime.HasValue);
                _db.Schedules!.Add(schedule);
            }
            a.GeneratedUntil = untilExclusive;
        }

        /// <summary>Deletes the generated schedules of an assignment from <paramref name="from"/> on; a week that started before is cut there.</summary>
        private async Task RemoveSchedulesAsync(int assignmentId, DateTime from)
        {
            var list = await _db.Schedules!.Include(s => s.ScheduleLines)
                .Where(s => s.ShiftAssignmentId == assignmentId && s.ToDate > from)
                .ToListAsync();
            foreach (var s in list)
            {
                if (s.FromDate >= from)
                {
                    if (s.ScheduleLines != null) _db.ScheduleLines!.RemoveRange(s.ScheduleLines);
                    _db.Schedules!.Remove(s);
                }
                else
                {
                    // keep the days before "from", drop the lines of the cut days (a week has each weekday once)
                    var keep = Enumerable.Range(0, (int)(from - s.FromDate).TotalDays).Select(i => s.FromDate.AddDays(i).DayOfWeek).ToHashSet();
                    if (s.ScheduleLines != null)
                        _db.ScheduleLines!.RemoveRange(s.ScheduleLines.Where(l => !keep.Contains(l.DayOfWeekID)));
                    s.ToDate = from;
                }
            }
        }

        // ================================================================== helpers

        private static int Mod(int x, int m) => ((x % m) + m) % m;
        private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
        private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;

        private static ResponseDTO Fail(List<string> errors) =>
            ResponseDTO.ErrorData(errors.Count == 1 ? errors[0] : "Validation failed", errors);

        private static ShiftTemplateDto ToDto(ShiftTemplateModel t, int usedIn)
        {
            var end = t.EndTime <= t.StartTime ? t.EndTime.Add(TimeSpan.FromDays(1)) : t.EndTime;
            return new ShiftTemplateDto
            {
                Id = t.Id,
                Name = t.Name,
                Code = t.Code,
                StartTime = TimeRequestHelpers.Hm(t.StartTime),
                EndTime = TimeRequestHelpers.Hm(t.EndTime),
                EndsNextDay = t.EndTime <= t.StartTime,
                GraceMinutes = t.GraceMinutes,
                FlexMinutes = t.FlexMinutes,
                AutoCheckOutTime = t.AutoCheckOutTime.HasValue ? TimeRequestHelpers.Hm(t.AutoCheckOutTime) : null,
                Color = t.Color,
                IsActive = t.IsActive,
                DurationMinutes = (int)(end - t.StartTime).TotalMinutes,
                UsedInRotations = usedIn,
            };
        }
    }
}

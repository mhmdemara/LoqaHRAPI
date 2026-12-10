using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Dtos.EmployeeRelations;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.EmployeeRelations
{
    /// <summary>
    /// Complaints from employees to HR. An anonymous complaint never shows its sender to HR (the sender
    /// still follows it and reads HR's answer). HR can turn a complaint into a disciplinary case.
    /// </summary>
    public interface IErComplaintService
    {
        Task<ResponseDTO> Submit(SubmitComplaintDto dto, int userId);
        Task<List<ErComplaintDto>> MineAsync(int userId);
        Task<ResponseDTO> Withdraw(int id, int userId);
        Task<ResponseDTO> List(ComplaintStatus? status, string? search);
        Task<ResponseDTO> Handle(HandleComplaintDto dto, int userId);
        Task<ResponseDTO> Escalate(EscalateComplaintDto dto, int userId);
    }

    public class ErComplaintService : IErComplaintService
    {
        private readonly ErCore _core;
        public ErComplaintService(ErCore core) => _core = core;

        public async Task<ResponseDTO> Submit(SubmitComplaintDto dto, int userId)
        {
            var errors = new List<string>();
            var subject = ErCore.Clean(dto.Subject, 200);
            var details = ErCore.Clean(dto.Details, 4000);
            if (subject == null) errors.Add("Subject is required");
            if (details == null) errors.Add("Details are required");
            if (!Enum.IsDefined(dto.Category)) errors.Add("Invalid category");
            if (dto.AgainstUserId == userId) errors.Add("Choose another employee");
            if (dto.AgainstUserId.HasValue && !await _core.Db.Users.AnyAsync(u => u.Id == dto.AgainstUserId)) errors.Add("Employee not found");
            if (errors.Count > 0) return ErCore.Fail(errors);
            var c = new ErComplaintModel
            {
                ComplaintNumber = await _core.NextAsync("CMP"), UserId = userId, IsAnonymous = dto.IsAnonymous, Category = dto.Category,
                Subject = subject!, Details = details!, AgainstUserId = dto.AgainstUserId, CreatedBy = userId,
            };
            _core.Db.ErComplaints.Add(c);
            await _core.Db.SaveChangesAsync();
            await _core.NotifyHrAsync($"شكوى جديدة {c.ComplaintNumber}", $"New complaint {c.ComplaintNumber}", userId);
            return ResponseDTO.Succeeded("Sent", new { c.Id, c.ComplaintNumber });
        }

        private async Task<List<ErComplaintDto>> DtosAsync(List<ErComplaintModel> rows, int? me, bool hr)
        {
            var people = await _core.Perf.PeopleAsync(rows.SelectMany(c => new int?[] { c.UserId, c.AgainstUserId, c.AssignedTo }));
            var caseIds = rows.Where(c => c.CaseId.HasValue).Select(c => c.CaseId!.Value).ToList();
            var cases = await _core.Db.ErCases.AsNoTracking().Where(c => caseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.CaseNumber);
            return rows.Select(c => new ErComplaintDto
            {
                Id = c.Id, ComplaintNumber = c.ComplaintNumber,
                Employee = hr && c.IsAnonymous ? null : ErCorePerson(people, c.UserId),
                IsAnonymous = c.IsAnonymous, Category = c.Category, Subject = c.Subject, Details = c.Details, AgainstUserId = hr ? c.AgainstUserId : null,
                AgainstName = Performance.PerformanceCore.Name(people, c.AgainstUserId), Status = c.Status, AssignedTo = hr ? c.AssignedTo : null,
                AssignedName = Performance.PerformanceCore.Name(people, c.AssignedTo), Response = c.Response, SubmittedAt = c.CreatedAt, ClosedAt = c.ClosedAt,
                CaseId = hr ? c.CaseId : null, CaseNumber = hr && c.CaseId.HasValue ? cases.GetValueOrDefault(c.CaseId.Value) : null, IsMine = c.UserId == me,
            }).ToList();
        }

        private static LoqaHR.Dtos.Performance.PerfPersonDto ErCorePerson(Dictionary<int, LoqaHR.Dtos.Performance.PerfPersonDto> people, int id) =>
            Performance.PerformanceCore.Person(people, id);

        public async Task<List<ErComplaintDto>> MineAsync(int userId) =>
            await DtosAsync(await _core.Db.ErComplaints.AsNoTracking().Where(c => c.UserId == userId).OrderByDescending(c => c.Id).ToListAsync(), userId, false);

        public async Task<ResponseDTO> Withdraw(int id, int userId)
        {
            var c = await _core.Db.ErComplaints.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
            if (c == null) return ResponseDTO.Error("Complaint not found");
            if (c.Status is not (ComplaintStatus.Submitted or ComplaintStatus.InReview)) return ResponseDTO.Error("The complaint is closed");
            c.Status = ComplaintStatus.Withdrawn;
            c.ClosedAt = DateTime.UtcNow;
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Withdrawn");
        }

        public async Task<ResponseDTO> List(ComplaintStatus? status, string? search)
        {
            var q = _core.Db.ErComplaints.AsNoTracking().AsQueryable();
            if (status.HasValue) q = q.Where(c => c.Status == status);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(c => c.ComplaintNumber.Contains(s) || c.Subject.Contains(s));
            }
            var rows = await q.OrderBy(c => c.Status != ComplaintStatus.Submitted && c.Status != ComplaintStatus.InReview).ThenByDescending(c => c.Id).Take(500).ToListAsync();
            return ResponseDTO.Succeeded(ErCore.Ok, await DtosAsync(rows, null, true));
        }

        public async Task<ResponseDTO> Handle(HandleComplaintDto dto, int userId)
        {
            var c = await _core.Db.ErComplaints.FirstOrDefaultAsync(x => x.Id == dto.Id);
            if (c == null) return ResponseDTO.Error("Complaint not found");
            if (c.Status is ComplaintStatus.Withdrawn or ComplaintStatus.Escalated) return ResponseDTO.Error("The complaint is closed");
            if (dto.Status is not (ComplaintStatus.InReview or ComplaintStatus.Resolved or ComplaintStatus.Rejected)) return ResponseDTO.Error("Invalid status");
            var response = ErCore.Clean(dto.Response, 3000);
            if (dto.Status != ComplaintStatus.InReview && response == null) return ResponseDTO.Error("Write the answer to the employee");
            if (dto.AssignedTo.HasValue && dto.AssignedTo == c.UserId) return ResponseDTO.Error("The sender can't handle his complaint");
            var changed = c.Status != dto.Status;
            c.Status = dto.Status;
            c.AssignedTo = dto.AssignedTo ?? c.AssignedTo ?? userId;
            c.Response = response ?? c.Response;
            c.ClosedAt = dto.Status == ComplaintStatus.InReview ? null : DateTime.UtcNow;
            c.UpdatedBy = userId;
            await _core.Db.SaveChangesAsync();
            if (changed)
                await _core.NotifyAsync(c.UserId, $"تحديث على شكواك {c.ComplaintNumber}", $"Your complaint {c.ComplaintNumber} was updated");
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> Escalate(EscalateComplaintDto dto, int userId)
        {
            var c = await _core.Db.ErComplaints.FirstOrDefaultAsync(x => x.Id == dto.Id);
            if (c == null) return ResponseDTO.Error("Complaint not found");
            if (c.Status is not (ComplaintStatus.Submitted or ComplaintStatus.InReview)) return ResponseDTO.Error("The complaint is closed");
            var target = dto.UserId > 0 ? dto.UserId : c.AgainstUserId ?? 0;
            if (target == 0 || !await _core.Db.Users.AnyAsync(u => u.Id == target)) return ResponseDTO.Error("Choose the employee the case is about");
            if (dto.ViolationId.HasValue && !await _core.Db.Violations.AnyAsync(v => v.Id == dto.ViolationId)) return ResponseDTO.Error("Violation not found");
            var ec = new ErCaseModel
            {
                CaseNumber = await _core.NextAsync("ER"), UserId = target, ViolationId = dto.ViolationId, IncidentDate = c.CreatedAt.Date,
                Source = ErCaseSource.Complaint, ReportedBy = userId, ComplaintId = c.Id, CreatedBy = userId,
                Description = $"[{c.ComplaintNumber}] {c.Subject}\n{c.Details}".Length > 3000 ? $"[{c.ComplaintNumber}] {c.Subject}\n{c.Details}"[..3000] : $"[{c.ComplaintNumber}] {c.Subject}\n{c.Details}",
            };
            _core.Db.ErCases.Add(ec);
            await _core.Db.SaveChangesAsync();
            c.CaseId = ec.Id;
            c.Status = ComplaintStatus.Escalated;
            c.ClosedAt = DateTime.UtcNow;
            c.Response ??= "تمت إحالة الشكوى إلى التحقيق.";
            c.UpdatedBy = userId;
            await _core.Db.SaveChangesAsync();
            await _core.NotifyAsync(c.UserId, $"أحيلت شكواك {c.ComplaintNumber} إلى التحقيق", $"Your complaint {c.ComplaintNumber} went to investigation");
            return ResponseDTO.Succeeded("Saved", new { ec.Id, ec.CaseNumber });
        }
    }
}

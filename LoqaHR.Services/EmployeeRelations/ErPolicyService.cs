using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Dtos.EmployeeRelations;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.EmployeeRelations
{
    /// <summary>
    /// Policies to acknowledge. HR writes a policy (text + optional PDF), targets every employee or some
    /// departments and publishes it; each publication is a new version that everyone acknowledges again
    /// (simple confirmation, or OTP signature when the policy asks for it). Reminders: daily job.
    /// </summary>
    public interface IErPolicyService
    {
        Task<ResponseDTO> Policies();
        Task<ResponseDTO> SavePolicy(SavePolicyDto dto, int userId);
        Task<ResponseDTO> Publish(int id, int userId);
        Task<ResponseDTO> Archive(int id, int userId);
        Task<ResponseDTO> DeletePolicy(int id);
        Task<ResponseDTO> UploadFile(int id, Stream content, string fileName, long length, int userId);
        Task<ResponseDTO> Acks(int policyId, bool pendingOnly);
        Task<ResponseDTO> RemindNow(int policyId);
        Task<List<ErPolicyDto>> MineAsync(int userId);
        Task<ResponseDTO> Acknowledge(int policyId, int userId);
    }

    public class ErPolicyService : IErPolicyService
    {
        private readonly ErCore _core;
        public ErPolicyService(ErCore core) => _core = core;

        public static List<string> Departments(ErPolicyModel p) =>
            string.IsNullOrWhiteSpace(p.DepartmentCodes) ? new() : p.DepartmentCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        /// <summary>Active employees a policy is for.</summary>
        public static IQueryable<int> Targets(AppDbContext db, ErPolicyModel p)
        {
            var depts = Departments(p);
            var q = db.Users.Where(u => u.Status == UserStatus.Active);
            if (depts.Count > 0) q = q.Where(u => u.DepartmentCode != null && depts.Contains(u.DepartmentCode));
            return q.Select(u => u.Id);
        }

        private async Task<ErPolicyDto> DtoAsync(ErPolicyModel p, bool counts)
        {
            var dto = new ErPolicyDto
            {
                Id = p.Id, Title = p.Title, Category = p.Category, Content = p.Content, FileId = p.FileId, Version = p.Version, Status = p.Status,
                PublishedAt = p.PublishedAt, RequiresAcknowledgement = p.RequiresAcknowledgement, RequiresSignature = p.RequiresSignature,
                DepartmentCodes = Departments(p), DueDays = p.DueDays, DueDate = p.PublishedAt?.Date.AddDays(p.DueDays),
            };
            if (p.FileId.HasValue) dto.FileName = await _core.Db.RecruitmentFiles.Where(f => f.Id == p.FileId).Select(f => f.FileName).FirstOrDefaultAsync();
            if (counts && p.Status != PolicyStatus.Draft)
            {
                var targets = Targets(_core.Db, p);
                dto.Targeted = await targets.CountAsync();
                dto.Acknowledged = await _core.Db.ErPolicyAcks.CountAsync(a => a.PolicyId == p.Id && a.Version == p.Version && targets.Contains(a.UserId));
            }
            return dto;
        }

        public async Task<ResponseDTO> Policies()
        {
            var rows = await _core.Db.ErPolicies.AsNoTracking().OrderBy(p => p.Status).ThenByDescending(p => p.PublishedAt).ThenBy(p => p.Title).ToListAsync();
            var list = new List<ErPolicyDto>();
            foreach (var p in rows) list.Add(await DtoAsync(p, true));
            return ResponseDTO.Succeeded(ErCore.Ok, list);
        }

        public async Task<ResponseDTO> SavePolicy(SavePolicyDto dto, int userId)
        {
            var errors = new List<string>();
            var title = ErCore.Clean(dto.Title, 200);
            var content = dto.Content?.Trim();
            if (title == null) errors.Add("Title is required");
            if (string.IsNullOrEmpty(content)) errors.Add("Write the policy text");
            if (dto.DueDays is < 1 or > 90) errors.Add("Days to acknowledge are 1 to 90");
            var depts = dto.DepartmentCodes.Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d.Trim()).Distinct().ToList();
            var codes = string.Join(",", depts);
            if (codes.Length > 1000) errors.Add("Too many departments");
            if (errors.Count > 0) return ErCore.Fail(errors);
            ErPolicyModel p;
            if (dto.Id > 0)
            {
                var found = await _core.Db.ErPolicies.FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Policy not found");
                if (found.Status == PolicyStatus.Archived) return ResponseDTO.Error("An archived policy can't be changed");
                p = found;
                // a change to a published policy waits as a draft of the next version
                if (p.Status == PolicyStatus.Published && (p.Content != content || p.Title != title)) p.Status = PolicyStatus.Draft;
            }
            else
            {
                p = new ErPolicyModel { CreatedBy = userId };
                _core.Db.ErPolicies.Add(p);
            }
            p.Title = title!;
            p.Category = ErCore.Clean(dto.Category, 100);
            p.Content = content!;
            p.RequiresAcknowledgement = dto.RequiresAcknowledgement;
            p.RequiresSignature = dto.RequiresAcknowledgement && dto.RequiresSignature;
            p.DepartmentCodes = codes.Length == 0 ? null : codes;
            p.DueDays = dto.DueDays;
            p.UpdatedBy = userId;
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", p.Id);
        }

        public async Task<ResponseDTO> Publish(int id, int userId)
        {
            var p = await _core.Db.ErPolicies.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return ResponseDTO.Error("Policy not found");
            if (p.Status == PolicyStatus.Published) return ResponseDTO.Error("Already published: change the text to publish a new version");
            p.Version++;
            p.Status = PolicyStatus.Published;
            p.PublishedAt = DateTime.UtcNow;
            p.UpdatedBy = userId;
            await _core.Db.SaveChangesAsync();
            if (p.RequiresAcknowledgement)
                foreach (var u in await Targets(_core.Db, p).ToListAsync())
                    await _core.NotifyAsync(u, $"سياسة جديدة للاطلاع والإقرار: {p.Title}", $"New policy to read and acknowledge: {p.Title}");
            return ResponseDTO.Succeeded("Published", p.Version);
        }

        public async Task<ResponseDTO> Archive(int id, int userId)
        {
            var p = await _core.Db.ErPolicies.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return ResponseDTO.Error("Policy not found");
            p.Status = PolicyStatus.Archived;
            p.UpdatedBy = userId;
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> DeletePolicy(int id)
        {
            var p = await _core.Db.ErPolicies.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return ResponseDTO.Error("Policy not found");
            if (p.Version > 0) return ResponseDTO.Error("A published policy is kept: archive it");
            _core.Db.ErPolicies.Remove(p);
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        public async Task<ResponseDTO> UploadFile(int id, Stream content, string fileName, long length, int userId)
        {
            var p = await _core.Db.ErPolicies.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return ResponseDTO.Error("Policy not found");
            var saved = await _core.Files.SaveAsync(RecruitmentEntity.ErPolicy, p.Id, RecruitmentFileCategory.Other, content, fileName, length, p.TenantId, userId, null);
            if (!saved.Ok) return ResponseDTO.Error(saved.Error ?? "Upload failed");
            await _core.Db.SaveChangesAsync();
            var old = p.FileId.HasValue ? await _core.Db.RecruitmentFiles.FirstOrDefaultAsync(f => f.Id == p.FileId) : null;
            if (old != null) old.IsDeleted = true;
            p.FileId = saved.File!.Id;
            if (p.Status == PolicyStatus.Published) p.Status = PolicyStatus.Draft;
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Uploaded");
        }

        public async Task<ResponseDTO> Acks(int policyId, bool pendingOnly)
        {
            var p = await _core.Db.ErPolicies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == policyId);
            if (p == null) return ResponseDTO.Error("Policy not found");
            var targets = await Targets(_core.Db, p).ToListAsync();
            var acks = await _core.Db.ErPolicyAcks.AsNoTracking().Where(a => a.PolicyId == p.Id && a.Version == p.Version).ToDictionaryAsync(a => a.UserId);
            var reminders = await _core.Db.ErPolicyReminders.AsNoTracking().Where(r => r.PolicyId == p.Id && r.Version == p.Version).ToDictionaryAsync(r => r.UserId, r => r.RemindedAt);
            var ids = pendingOnly ? targets.Where(t => !acks.ContainsKey(t)).ToList() : targets;
            var people = await _core.Perf.PeopleAsync(ids.Select(i => (int?)i));
            var rows = ids.Select(i => new PolicyAckRowDto
            {
                Employee = Performance.PerformanceCore.Person(people, i), AcknowledgedAt = acks.TryGetValue(i, out var a) ? a.AcknowledgedAt : null,
                Signed = a?.SignatureId != null, RemindedAt = reminders.TryGetValue(i, out var r) ? r : null,
            }).OrderBy(r => r.AcknowledgedAt.HasValue).ThenBy(r => r.Employee.Name).ToList();
            return ResponseDTO.Succeeded(ErCore.Ok, rows);
        }

        public async Task<ResponseDTO> RemindNow(int policyId)
        {
            var p = await _core.Db.ErPolicies.FirstOrDefaultAsync(x => x.Id == policyId && x.Status == PolicyStatus.Published);
            if (p == null) return ResponseDTO.Error("Policy not found");
            var n = await RemindAsync(_core, p, null);
            return ResponseDTO.Succeeded("Sent", n);
        }

        /// <summary>Reminds the employees who did not acknowledge (not reminded within <paramref name="everyDays"/>; null = all now).</summary>
        public static async Task<int> RemindAsync(ErCore core, ErPolicyModel p, int? everyDays)
        {
            var targets = Targets(core.Db, p);
            var pending = await targets.Where(u => !core.Db.ErPolicyAcks.Any(a => a.PolicyId == p.Id && a.Version == p.Version && a.UserId == u)).ToListAsync();
            var reminders = await core.Db.ErPolicyReminders.Where(r => r.PolicyId == p.Id && r.Version == p.Version).ToDictionaryAsync(r => r.UserId);
            var now = DateTime.UtcNow;
            var n = 0;
            foreach (var u in pending)
            {
                reminders.TryGetValue(u, out var r);
                if (everyDays.HasValue && r != null && r.RemindedAt > now.AddDays(-everyDays.Value)) continue;
                if (r == null) core.Db.ErPolicyReminders.Add(new ErPolicyReminderModel { PolicyId = p.Id, Version = p.Version, UserId = u, RemindedAt = now });
                else r.RemindedAt = now;
                await core.NotifyAsync(u, $"تذكير: يرجى الاطلاع على سياسة \"{p.Title}\" والإقرار بها", $"Reminder: please read and acknowledge \"{p.Title}\"");
                n++;
            }
            await core.Db.SaveChangesAsync();
            return n;
        }

        public async Task<List<ErPolicyDto>> MineAsync(int userId)
        {
            var dept = await _core.Db.Users.Where(u => u.Id == userId).Select(u => u.DepartmentCode).FirstOrDefaultAsync();
            var rows = await _core.Db.ErPolicies.AsNoTracking().Where(p => p.Status == PolicyStatus.Published).OrderByDescending(p => p.PublishedAt).ToListAsync();
            rows = rows.Where(p => Departments(p) is var d && (d.Count == 0 || (dept != null && d.Contains(dept)))).ToList();
            var ids = rows.Select(p => p.Id).ToList();
            var acks = await _core.Db.ErPolicyAcks.AsNoTracking().Where(a => ids.Contains(a.PolicyId) && a.UserId == userId).ToListAsync();
            var today = DateTime.Now.Date;
            var list = new List<ErPolicyDto>();
            foreach (var p in rows)
            {
                var dto = await DtoAsync(p, false);
                dto.MyAcknowledgedAt = acks.FirstOrDefault(a => a.PolicyId == p.Id && a.Version == p.Version)?.AcknowledgedAt;
                dto.IsOverdue = p.RequiresAcknowledgement && dto.MyAcknowledgedAt == null && dto.DueDate < today;
                list.Add(dto);
            }
            return list.OrderBy(p => p.RequiresAcknowledgement && p.MyAcknowledgedAt == null ? 0 : 1).ThenByDescending(p => p.PublishedAt).ToList();
        }

        /// <summary>Simple acknowledgement (policies that do not ask for a signature).</summary>
        public async Task<ResponseDTO> Acknowledge(int policyId, int userId)
        {
            var p = (await MineAsync(userId)).FirstOrDefault(x => x.Id == policyId);
            if (p == null) return ResponseDTO.Error("Policy not found");
            if (!p.RequiresAcknowledgement) return ResponseDTO.Error("This policy needs no acknowledgement");
            if (p.RequiresSignature) return ResponseDTO.Error("Sign this policy with the code sent to you");
            if (p.MyAcknowledgedAt != null) return ResponseDTO.Error("Already acknowledged");
            _core.Db.ErPolicyAcks.Add(new ErPolicyAckModel { PolicyId = p.Id, Version = p.Version, UserId = userId, AcknowledgedAt = DateTime.UtcNow, CreatedBy = userId });
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Acknowledged");
        }
    }
}

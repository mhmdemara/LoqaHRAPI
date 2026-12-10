using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Dtos.EmployeeRelations;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.EmployeeRelations
{
    /// <summary>HR setup: the company's violations and penalties list, and the letter templates.</summary>
    public interface IErSetupService
    {
        Task<ResponseDTO> Violations(bool all);
        Task<ResponseDTO> SaveViolation(SaveViolationDto dto, int userId);
        Task<ResponseDTO> DeleteViolation(int id);
        Task<ResponseDTO> LoadDefaults(int userId);
        Task<ResponseDTO> Templates();
        Task<ResponseDTO> SaveTemplate(LetterTemplateDto dto, int userId);
        Task<ResponseDTO> DeleteTemplate(int id);
    }

    public class ErSetupService : IErSetupService
    {
        private readonly ErCore _core;
        public ErSetupService(ErCore core) => _core = core;

        public async Task<ResponseDTO> Violations(bool all)
        {
            var q = _core.Db.Violations.AsNoTracking().Include(v => v.Steps).AsQueryable();
            if (!all) q = q.Where(v => v.IsActive);
            var rows = await q.OrderBy(v => v.Category).ThenBy(v => v.SortOrder).ThenBy(v => v.Code).ToListAsync();
            var counts = await _core.Db.ErCases.Where(c => c.ViolationId != null).GroupBy(c => c.ViolationId!.Value)
                .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            return ResponseDTO.Succeeded(ErCore.Ok, rows.Select(v => new ViolationDto
            {
                Id = v.Id, Code = v.Code, Name = v.Name, Description = v.Description, Category = v.Category, IsActive = v.IsActive, SortOrder = v.SortOrder,
                Steps = v.Steps.OrderBy(s => s.Occurrence).Select(s => new PenaltyStepDto { Occurrence = s.Occurrence, PenaltyType = s.PenaltyType, Value = s.Value }).ToList(),
                CasesCount = counts.GetValueOrDefault(v.Id),
            }).ToList());
        }

        public async Task<ResponseDTO> SaveViolation(SaveViolationDto dto, int userId)
        {
            var errors = new List<string>();
            var code = ErCore.Clean(dto.Code, 20)?.ToUpperInvariant();
            var name = ErCore.Clean(dto.Name, 400);
            if (code == null) errors.Add("Code is required");
            if (name == null) errors.Add("Name is required");
            if (!Enum.IsDefined(dto.Category)) errors.Add("Invalid category");
            if (dto.Steps.Count is 0 or > 6) errors.Add("Add 1 to 6 penalty steps");
            foreach (var s in dto.Steps)
            {
                if (!Enum.IsDefined(s.PenaltyType)) { errors.Add("Invalid penalty"); continue; }
                var e = ErCore.CheckValue(s.PenaltyType, s.Value);
                if (e != null) errors.Add($"Step {s.Occurrence}: {e}");
            }
            if (code != null && await _core.Db.Violations.AnyAsync(v => v.Code == code && v.Id != dto.Id)) errors.Add("This code is already used");
            if (errors.Count > 0) return ErCore.Fail(errors.Distinct().ToList());

            ViolationModel v;
            if (dto.Id > 0)
            {
                var found = await _core.Db.Violations.Include(x => x.Steps).FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Violation not found");
                v = found;
                _core.Db.ViolationPenaltySteps.RemoveRange(v.Steps);
                v.Steps.Clear();
                await _core.Db.SaveChangesAsync();
            }
            else
            {
                v = new ViolationModel { CreatedBy = userId };
                _core.Db.Violations.Add(v);
            }
            v.Code = code!;
            v.Name = name!;
            v.Description = ErCore.Clean(dto.Description, 1000);
            v.Category = dto.Category;
            v.IsActive = dto.IsActive;
            v.SortOrder = dto.SortOrder;
            v.UpdatedBy = userId;
            var i = 1;
            foreach (var s in dto.Steps.OrderBy(s => s.Occurrence))
                v.Steps.Add(new ViolationPenaltyStepModel { Occurrence = i++, PenaltyType = s.PenaltyType, Value = NeedsValue(s.PenaltyType) ? s.Value : 0, CreatedBy = userId });
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", v.Id);
        }

        public static bool NeedsValue(PenaltyType t) => t is PenaltyType.WagePercent or PenaltyType.WageDays or PenaltyType.Suspension;

        /// <summary>A violation used by cases is deactivated instead.</summary>
        public async Task<ResponseDTO> DeleteViolation(int id)
        {
            var v = await _core.Db.Violations.FirstOrDefaultAsync(x => x.Id == id);
            if (v == null) return ResponseDTO.Error("Violation not found");
            if (await _core.Db.ErCases.AnyAsync(c => c.ViolationId == id) || await _core.Db.ErPenalties.AnyAsync(p => p.ViolationId == id))
            {
                v.IsActive = false;
                await _core.Db.SaveChangesAsync();
                return ResponseDTO.Succeeded("Used by cases: deactivated");
            }
            _core.Db.Violations.Remove(v);
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        /// <summary>Adds the default violations (codes not in the list yet) and the missing letter templates.</summary>
        public async Task<ResponseDTO> LoadDefaults(int userId)
        {
            var codes = await _core.Db.Violations.Select(v => v.Code).ToListAsync();
            var order = 0;
            var added = 0;
            foreach (var (code, cat, name, steps) in ErDefaults.Violations)
            {
                order++;
                if (codes.Contains(code)) continue;
                var v = new ViolationModel { Code = code, Category = cat, Name = name, SortOrder = order, CreatedBy = userId };
                var i = 1;
                foreach (var (t, val) in steps) v.Steps.Add(new ViolationPenaltyStepModel { Occurrence = i++, PenaltyType = t, Value = val, CreatedBy = userId });
                _core.Db.Violations.Add(v);
                added++;
            }
            var types = await _core.Db.ErLetterTemplates.Select(t => t.Type).ToListAsync();
            var templates = 0;
            foreach (var (type, name, subject, body, sign) in ErDefaults.Templates.Where(t => !types.Contains(t.Type)))
            {
                _core.Db.ErLetterTemplates.Add(new ErLetterTemplateModel { Type = type, Name = name, Subject = subject, Body = body, RequiresSignature = sign, CreatedBy = userId });
                templates++;
            }
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Loaded", new { violations = added, templates });
        }

        public async Task<ResponseDTO> Templates() =>
            ResponseDTO.Succeeded(ErCore.Ok, await _core.Db.ErLetterTemplates.AsNoTracking().OrderBy(t => t.Type).ThenBy(t => t.Name)
                .Select(t => new LetterTemplateDto { Id = t.Id, Type = t.Type, Name = t.Name, Subject = t.Subject, Body = t.Body, RequiresSignature = t.RequiresSignature, IsActive = t.IsActive })
                .ToListAsync());

        public async Task<ResponseDTO> SaveTemplate(LetterTemplateDto dto, int userId)
        {
            var errors = new List<string>();
            var name = ErCore.Clean(dto.Name, 150);
            var subject = ErCore.Clean(dto.Subject, 300);
            var body = dto.Body?.Trim();
            if (name == null) errors.Add("Name is required");
            if (subject == null) errors.Add("Subject is required");
            if (string.IsNullOrEmpty(body)) errors.Add("Body is required");
            else if (body.Length > 8000) errors.Add("The body is too long (8000 characters)");
            if (!Enum.IsDefined(dto.Type)) errors.Add("Invalid type");
            if (errors.Count > 0) return ErCore.Fail(errors);
            ErLetterTemplateModel t;
            if (dto.Id > 0)
            {
                var found = await _core.Db.ErLetterTemplates.FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Template not found");
                t = found;
            }
            else
            {
                t = new ErLetterTemplateModel { CreatedBy = userId };
                _core.Db.ErLetterTemplates.Add(t);
            }
            t.Type = dto.Type;
            t.Name = name!;
            t.Subject = subject!;
            t.Body = body!;
            t.RequiresSignature = dto.RequiresSignature;
            t.IsActive = dto.IsActive;
            t.UpdatedBy = userId;
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", t.Id);
        }

        public async Task<ResponseDTO> DeleteTemplate(int id)
        {
            var t = await _core.Db.ErLetterTemplates.FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return ResponseDTO.Error("Template not found");
            _core.Db.ErLetterTemplates.Remove(t);
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }
    }
}

using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Organization;
using LoqaHR.Dtos.Organization;
using LoqaHR.Services.RequestTypes;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Organization
{
    /// <summary>
    /// Company structure: departments, business units, job positions, official holidays and the org chart.
    /// Every list is the current company's (global query filters in AppDbContext).
    /// Employees are linked by code (AppUser.DepartmentCode / BusinessUnitCode, as the ERP sends them),
    /// so a code that employees use cannot be changed or deleted.
    /// </summary>
    public interface IOrganizationService
    {
        Task<ResponseDTO> GetDepartments();
        Task<ResponseDTO> CreateDepartment(CreateDepartment dto);
        Task<ResponseDTO> UpdateDepartment(UpdateDepartment dto);
        Task<ResponseDTO> DeleteDepartment(int id);

        Task<ResponseDTO> GetBusinessUnits();
        Task<ResponseDTO> CreateBusinessUnit(CreateBusinessUnit dto);
        Task<ResponseDTO> UpdateBusinessUnit(UpdateBusinessUnit dto);
        Task<ResponseDTO> DeleteBusinessUnit(int id);

        Task<ResponseDTO> GetJobPositions();
        Task<ResponseDTO> CreateJobPosition(CreateJobPosition dto);
        Task<ResponseDTO> UpdateJobPosition(UpdateJobPosition dto);
        Task<ResponseDTO> DeleteJobPosition(int id);

        Task<ResponseDTO> GetHolidays(int? year);
        Task<ResponseDTO> CreateHoliday(CreateHoliday dto);
        Task<ResponseDTO> UpdateHoliday(UpdateHoliday dto);
        Task<ResponseDTO> DeleteHoliday(int id);

        Task<ResponseDTO> GetOrgChart();
    }

    public class OrganizationService : IOrganizationService
    {
        private const string Ok = "Done";
        private readonly AppDbContext _db;

        public OrganizationService(AppDbContext db)
        {
            _db = db;
        }

        // ================================================================ departments

        public async Task<ResponseDTO> GetDepartments()
        {
            var counts = await ActiveEmployees()
                .Where(u => u.DepartmentCode != null && u.DepartmentCode != "")
                .GroupBy(u => u.DepartmentCode!)
                .Select(g => new { Code = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Code, x => x.Count, StringComparer.OrdinalIgnoreCase);

            var rows = await _db.Departments.AsNoTracking()
                .OrderBy(d => d.Name)
                .Select(d => new DepartmentDto
                {
                    Id = d.Id,
                    Name = d.Name,
                    Code = d.Code,
                    Description = d.Description,
                    ParentId = d.ParentId,
                    ParentName = d.Parent != null ? d.Parent.Name : null,
                    BusinessUnitId = d.BusinessUnitId,
                    BusinessUnitName = d.BusinessUnit != null ? d.BusinessUnit.Name : null,
                    ManagerUserId = d.ManagerUserId,
                    CostCenterCode = d.CostCenterCode,
                    IsActive = d.IsActive,
                })
                .ToListAsync();

            await FillManagerNames(rows.Select(r => r.ManagerUserId), (id, name) =>
            {
                foreach (var r in rows.Where(r => r.ManagerUserId == id)) r.ManagerName = name;
            });
            foreach (var r in rows) r.EmployeeCount = counts.TryGetValue(r.Code, out var c) ? c : 0;
            return ResponseDTO.Succeeded(Ok, rows);
        }

        public async Task<ResponseDTO> CreateDepartment(CreateDepartment dto)
        {
            var v = new RequestTypeValidation();
            var name = v.Required(dto?.Name, "Name", 120);
            var code = v.Required(dto?.Code, "Code", 60);
            var description = v.Optional(dto?.Description, "Description", 300);
            var costCenter = v.Optional(dto?.CostCenterCode, "Cost center", 60);
            if (dto == null) return ResponseDTO.Error("Invalid data");
            await CheckDepartmentLinks(v, dto, null);
            if (v.IsValid && await _db.Departments.AnyAsync(d => d.Code == code))
                v.Add($"Department code \"{code}\" already exists");
            if (!v.IsValid) return v.ToResponse();

            var entity = new DepartmentModel
            {
                Name = name,
                Code = code,
                Description = description,
                ParentId = dto.ParentId,
                BusinessUnitId = dto.BusinessUnitId,
                ManagerUserId = dto.ManagerUserId,
                CostCenterCode = costCenter,
                IsActive = dto.IsActive,
            };
            _db.Departments.Add(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> UpdateDepartment(UpdateDepartment dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var entity = await _db.Departments.FirstOrDefaultAsync(d => d.Id == dto.Id);
            if (entity == null) return ResponseDTO.Error("Department not found");

            var v = new RequestTypeValidation();
            var name = v.Required(dto.Name, "Name", 120);
            var code = v.Required(dto.Code, "Code", 60);
            var description = v.Optional(dto.Description, "Description", 300);
            var costCenter = v.Optional(dto.CostCenterCode, "Cost center", 60);
            await CheckDepartmentLinks(v, dto, dto.Id);
            if (v.IsValid && await _db.Departments.AnyAsync(d => d.Code == code && d.Id != dto.Id))
                v.Add($"Department code \"{code}\" already exists");
            if (v.IsValid && !string.Equals(entity.Code, code, StringComparison.OrdinalIgnoreCase)
                && await ActiveEmployees().AnyAsync(u => u.DepartmentCode == entity.Code))
                v.Add("The code can't be changed while employees are linked to it");
            if (!v.IsValid) return v.ToResponse();

            entity.Name = name;
            entity.Code = code;
            entity.Description = description;
            entity.ParentId = dto.ParentId;
            entity.BusinessUnitId = dto.BusinessUnitId;
            entity.ManagerUserId = dto.ManagerUserId;
            entity.CostCenterCode = costCenter;
            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> DeleteDepartment(int id)
        {
            var entity = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id);
            if (entity == null) return ResponseDTO.Error("Department not found");

            var used = new List<string>();
            if (await ActiveEmployees().AnyAsync(u => u.DepartmentCode == entity.Code)) used.Add("employees");
            if (await _db.Departments.AnyAsync(d => d.ParentId == id)) used.Add("sub-departments");
            if (await _db.JobPositions.AnyAsync(p => p.DepartmentId == id)) used.Add("job positions");
            if (used.Count > 0)
                return ResponseDTO.Error("Department can't be deleted because it has " + string.Join(", ", used));

            _db.Departments.Remove(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        private async Task CheckDepartmentLinks(RequestTypeValidation v, CreateDepartment dto, int? selfId)
        {
            if (dto.ParentId.HasValue)
            {
                if (dto.ParentId == selfId) v.Add("A department can't be its own parent");
                else if (!await _db.Departments.AnyAsync(d => d.Id == dto.ParentId)) v.Add("Parent department not found");
                else if (selfId.HasValue && await IsDescendant(dto.ParentId.Value, selfId.Value))
                    v.Add("The parent can't be one of this department's sub-departments");
            }
            if (dto.BusinessUnitId.HasValue && !await _db.BusinessUnits.AnyAsync(b => b.Id == dto.BusinessUnitId))
                v.Add("Business unit not found");
            if (dto.ManagerUserId.HasValue && !await _db.Users.AnyAsync(u => u.Id == dto.ManagerUserId))
                v.Add("Manager not found");
        }

        /// <summary>True when <paramref name="candidateId"/> sits under <paramref name="rootId"/> (would make a loop).</summary>
        private async Task<bool> IsDescendant(int candidateId, int rootId)
        {
            var parents = await _db.Departments.AsNoTracking().Select(d => new { d.Id, d.ParentId }).ToListAsync();
            var byId = parents.ToDictionary(p => p.Id, p => p.ParentId);
            var current = (int?)candidateId;
            for (var guard = 0; current.HasValue && guard < 1000; guard++)
            {
                if (current == rootId) return true;
                current = byId.TryGetValue(current.Value, out var parent) ? parent : null;
            }
            return false;
        }

        // ================================================================ business units

        public async Task<ResponseDTO> GetBusinessUnits()
        {
            var counts = await ActiveEmployees()
                .Where(u => u.BusinessUnitCode != null && u.BusinessUnitCode != "")
                .GroupBy(u => u.BusinessUnitCode!)
                .Select(g => new { Code = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Code, x => x.Count, StringComparer.OrdinalIgnoreCase);

            var rows = await _db.BusinessUnits.AsNoTracking()
                .OrderBy(b => b.Name)
                .Select(b => new BusinessUnitDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    Code = b.Code,
                    Description = b.Description,
                    ManagerUserId = b.ManagerUserId,
                    IsActive = b.IsActive,
                })
                .ToListAsync();

            await FillManagerNames(rows.Select(r => r.ManagerUserId), (id, name) =>
            {
                foreach (var r in rows.Where(r => r.ManagerUserId == id)) r.ManagerName = name;
            });
            foreach (var r in rows) r.EmployeeCount = counts.TryGetValue(r.Code, out var c) ? c : 0;
            return ResponseDTO.Succeeded(Ok, rows);
        }

        public async Task<ResponseDTO> CreateBusinessUnit(CreateBusinessUnit dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var v = new RequestTypeValidation();
            var name = v.Required(dto.Name, "Name", 120);
            var code = v.Required(dto.Code, "Code", 60);
            var description = v.Optional(dto.Description, "Description", 300);
            if (dto.ManagerUserId.HasValue && !await _db.Users.AnyAsync(u => u.Id == dto.ManagerUserId)) v.Add("Manager not found");
            if (v.IsValid && await _db.BusinessUnits.AnyAsync(b => b.Code == code))
                v.Add($"Business unit code \"{code}\" already exists");
            if (!v.IsValid) return v.ToResponse();

            var entity = new BusinessUnitModel
            {
                Name = name,
                Code = code,
                Description = description,
                ManagerUserId = dto.ManagerUserId,
                IsActive = dto.IsActive,
            };
            _db.BusinessUnits.Add(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> UpdateBusinessUnit(UpdateBusinessUnit dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var entity = await _db.BusinessUnits.FirstOrDefaultAsync(b => b.Id == dto.Id);
            if (entity == null) return ResponseDTO.Error("Business unit not found");

            var v = new RequestTypeValidation();
            var name = v.Required(dto.Name, "Name", 120);
            var code = v.Required(dto.Code, "Code", 60);
            var description = v.Optional(dto.Description, "Description", 300);
            if (dto.ManagerUserId.HasValue && !await _db.Users.AnyAsync(u => u.Id == dto.ManagerUserId)) v.Add("Manager not found");
            if (v.IsValid && await _db.BusinessUnits.AnyAsync(b => b.Code == code && b.Id != dto.Id))
                v.Add($"Business unit code \"{code}\" already exists");
            if (v.IsValid && !string.Equals(entity.Code, code, StringComparison.OrdinalIgnoreCase)
                && await ActiveEmployees().AnyAsync(u => u.BusinessUnitCode == entity.Code))
                v.Add("The code can't be changed while employees are linked to it");
            if (!v.IsValid) return v.ToResponse();

            entity.Name = name;
            entity.Code = code;
            entity.Description = description;
            entity.ManagerUserId = dto.ManagerUserId;
            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> DeleteBusinessUnit(int id)
        {
            var entity = await _db.BusinessUnits.FirstOrDefaultAsync(b => b.Id == id);
            if (entity == null) return ResponseDTO.Error("Business unit not found");

            var used = new List<string>();
            if (await ActiveEmployees().AnyAsync(u => u.BusinessUnitCode == entity.Code)) used.Add("employees");
            if (await _db.Departments.AnyAsync(d => d.BusinessUnitId == id)) used.Add("departments");
            if (used.Count > 0)
                return ResponseDTO.Error("Business unit can't be deleted because it has " + string.Join(", ", used));

            _db.BusinessUnits.Remove(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================ job positions

        public async Task<ResponseDTO> GetJobPositions()
        {
            var rows = await _db.JobPositions.AsNoTracking()
                .OrderBy(p => p.Title)
                .Select(p => new JobPositionDto
                {
                    Id = p.Id,
                    Title = p.Title,
                    Code = p.Code,
                    DepartmentId = p.DepartmentId,
                    DepartmentName = p.Department != null ? p.Department.Name : null,
                    ReportsToId = p.ReportsToId,
                    ReportsToTitle = p.ReportsTo != null ? p.ReportsTo.Title : null,
                    Grade = p.Grade,
                    Headcount = p.Headcount,
                    IsActive = p.IsActive,
                })
                .ToListAsync();

            // filled seats = active employees with the same job name (and the same department code when the position has one)
            var deptCodes = await _db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Code);
            var staff = await ActiveEmployees()
                .Where(u => u.JobName != null && u.JobName != "")
                .Select(u => new { u.JobName, u.DepartmentCode })
                .ToListAsync();
            foreach (var r in rows)
            {
                var dept = r.DepartmentId.HasValue && deptCodes.TryGetValue(r.DepartmentId.Value, out var c) ? c : null;
                r.Filled = staff.Count(s => string.Equals(s.JobName, r.Title, StringComparison.OrdinalIgnoreCase)
                    && (dept == null || string.Equals(s.DepartmentCode, dept, StringComparison.OrdinalIgnoreCase)));
            }
            return ResponseDTO.Succeeded(Ok, rows);
        }

        public async Task<ResponseDTO> CreateJobPosition(CreateJobPosition dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var v = new RequestTypeValidation();
            var title = v.Required(dto.Title, "Title", 120);
            var code = v.Required(dto.Code, "Code", 60);
            var grade = v.Optional(dto.Grade, "Grade", 40);
            v.Range(dto.Headcount, "Headcount", 0, 10000);
            await CheckPositionLinks(v, dto, null);
            if (v.IsValid && await _db.JobPositions.AnyAsync(p => p.Code == code))
                v.Add($"Position code \"{code}\" already exists");
            if (!v.IsValid) return v.ToResponse();

            var entity = new JobPositionModel
            {
                Title = title,
                Code = code,
                DepartmentId = dto.DepartmentId,
                ReportsToId = dto.ReportsToId,
                Grade = grade,
                Headcount = dto.Headcount,
                IsActive = dto.IsActive,
            };
            _db.JobPositions.Add(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> UpdateJobPosition(UpdateJobPosition dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var entity = await _db.JobPositions.FirstOrDefaultAsync(p => p.Id == dto.Id);
            if (entity == null) return ResponseDTO.Error("Position not found");

            var v = new RequestTypeValidation();
            var title = v.Required(dto.Title, "Title", 120);
            var code = v.Required(dto.Code, "Code", 60);
            var grade = v.Optional(dto.Grade, "Grade", 40);
            v.Range(dto.Headcount, "Headcount", 0, 10000);
            await CheckPositionLinks(v, dto, dto.Id);
            if (v.IsValid && await _db.JobPositions.AnyAsync(p => p.Code == code && p.Id != dto.Id))
                v.Add($"Position code \"{code}\" already exists");
            if (!v.IsValid) return v.ToResponse();

            entity.Title = title;
            entity.Code = code;
            entity.DepartmentId = dto.DepartmentId;
            entity.ReportsToId = dto.ReportsToId;
            entity.Grade = grade;
            entity.Headcount = dto.Headcount;
            entity.IsActive = dto.IsActive;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> DeleteJobPosition(int id)
        {
            var entity = await _db.JobPositions.FirstOrDefaultAsync(p => p.Id == id);
            if (entity == null) return ResponseDTO.Error("Position not found");
            if (await _db.JobPositions.AnyAsync(p => p.ReportsToId == id))
                return ResponseDTO.Error("Position can't be deleted because other positions report to it");

            _db.JobPositions.Remove(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        private async Task CheckPositionLinks(RequestTypeValidation v, CreateJobPosition dto, int? selfId)
        {
            if (dto.DepartmentId.HasValue && !await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId))
                v.Add("Department not found");
            if (dto.ReportsToId.HasValue)
            {
                if (dto.ReportsToId == selfId) v.Add("A position can't report to itself");
                else if (!await _db.JobPositions.AnyAsync(p => p.Id == dto.ReportsToId)) v.Add("Reports-to position not found");
                else if (selfId.HasValue)
                {
                    var links = await _db.JobPositions.AsNoTracking().Select(p => new { p.Id, p.ReportsToId }).ToListAsync();
                    var byId = links.ToDictionary(p => p.Id, p => p.ReportsToId);
                    var current = dto.ReportsToId;
                    for (var guard = 0; current.HasValue && guard < 1000; guard++)
                    {
                        if (current == selfId) { v.Add("The reports-to position can't be under this position"); break; }
                        current = byId.TryGetValue(current.Value, out var next) ? next : null;
                    }
                }
            }
        }

        // ================================================================ holidays

        public async Task<ResponseDTO> GetHolidays(int? year)
        {
            var query = _db.Holidays.AsNoTracking().AsQueryable();
            if (year.HasValue) query = query.Where(h => h.Date.Year == year.Value);
            var rows = await query.OrderBy(h => h.Date)
                .Select(h => new HolidayDto { Id = h.Id, Name = h.Name, Date = h.Date })
                .ToListAsync();
            return ResponseDTO.Succeeded(Ok, rows);
        }

        public async Task<ResponseDTO> CreateHoliday(CreateHoliday dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var v = new RequestTypeValidation();
            var name = v.Required(dto.Name, "Name", 120);
            var date = dto.Date.Date;
            CheckHolidayDate(v, date);
            if (v.IsValid && await _db.Holidays.AnyAsync(h => h.Date == date))
                v.Add($"There is already a holiday on {date:yyyy-MM-dd}");
            if (!v.IsValid) return v.ToResponse();

            var entity = new HolidayModel { Name = name, Date = date };
            _db.Holidays.Add(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> UpdateHoliday(UpdateHoliday dto)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var entity = await _db.Holidays.FirstOrDefaultAsync(h => h.Id == dto.Id);
            if (entity == null) return ResponseDTO.Error("Holiday not found");

            var v = new RequestTypeValidation();
            var name = v.Required(dto.Name, "Name", 120);
            var date = dto.Date.Date;
            CheckHolidayDate(v, date);
            if (v.IsValid && await _db.Holidays.AnyAsync(h => h.Date == date && h.Id != dto.Id))
                v.Add($"There is already a holiday on {date:yyyy-MM-dd}");
            if (!v.IsValid) return v.ToResponse();

            entity.Name = name;
            entity.Date = date;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> DeleteHoliday(int id)
        {
            var entity = await _db.Holidays.FirstOrDefaultAsync(h => h.Id == id);
            if (entity == null) return ResponseDTO.Error("Holiday not found");
            _db.Holidays.Remove(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        private static void CheckHolidayDate(RequestTypeValidation v, DateTime date)
        {
            if (date.Year < 2000 || date.Year > 2100) v.Add("Date is not valid");
        }

        // ================================================================ org chart

        public async Task<ResponseDTO> GetOrgChart()
        {
            var deptNames = await _db.Departments.AsNoTracking()
                .Select(d => new { d.Code, d.Name })
                .ToListAsync();
            var names = deptNames
                .GroupBy(d => d.Code, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().Name, StringComparer.OrdinalIgnoreCase);

            var people = await ActiveEmployees()
                .OrderBy(u => u.FirstName)
                .Select(u => new OrgChartNodeDto
                {
                    Id = u.Id,
                    Name = (u.FirstName + " " + u.LastName).Trim(),
                    JobName = u.JobName,
                    DepartmentCode = u.DepartmentCode,
                    ManagerId = u.ParentId,
                })
                .ToListAsync();

            var ids = people.Select(p => p.Id).ToHashSet();
            foreach (var p in people)
            {
                if (p.DepartmentCode != null && names.TryGetValue(p.DepartmentCode, out var n)) p.DepartmentName = n;
                // a manager who is not in the list (inactive / other company) -> shown at the top
                if (p.ManagerId.HasValue && (!ids.Contains(p.ManagerId.Value) || p.ManagerId == p.Id)) p.ManagerId = null;
            }
            return ResponseDTO.Succeeded(Ok, people);
        }

        // ================================================================ helpers

        private IQueryable<LoqaHR.Access.Identity.AppUser> ActiveEmployees() =>
            _db.Users.AsNoTracking().Where(u => u.Status == UserStatus.Active);

        private async Task FillManagerNames(IEnumerable<int?> ids, Action<int, string> apply)
        {
            var list = ids.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
            if (list.Count == 0) return;
            var names = await _db.Users.AsNoTracking().Where(u => list.Contains(u.Id))
                .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName })
                .ToListAsync();
            foreach (var n in names) apply(n.Id, n.Name.Trim());
        }
    }
}

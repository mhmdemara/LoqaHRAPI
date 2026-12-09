using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Dtos.Employee;
using LoqaHR.Services.RequestTypes;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Employee
{
    // ====================================================================== document types

    public interface IEmployeeDocumentType
    {
        Task<ResponseDTO> GetAll();
        Task<ResponseDTO> GetByID(int id);
        Task<ResponseDTO> CreateNew(int userId, CreateEmployeeDocumentType request);
        Task<ResponseDTO> UpdateRequest(int userId, UpdateEmployeeDocumentType request);
        Task<ResponseDTO> DeleteRequest(int id);
    }

    /// <summary>CRUD for <see cref="EmployeeDocumentTypeModel"/> (same pattern as the request types).</summary>
    public class EmployeeDocumentTypeRepo : IEmployeeDocumentType
    {
        private readonly AppDbContext _context;

        public EmployeeDocumentTypeRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ResponseDTO> GetAll()
        {
            var items = await _context.EmployeeDocumentTypes.OrderBy(x => x.Name).Select(ToDto()).ToListAsync();
            return ResponseDTO.Succeeded("Done", items);
        }

        public async Task<ResponseDTO> GetByID(int id)
        {
            var item = await _context.EmployeeDocumentTypes.Where(x => x.Id == id).Select(ToDto()).FirstOrDefaultAsync();
            return item == null ? ResponseDTO.Error("Document type not found") : ResponseDTO.Succeeded("Done", item);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreateEmployeeDocumentType request)
        {
            if (request == null) return ResponseDTO.Error("Invalid data");
            var (v, name) = Validate(request);
            if (v.IsValid && await NameExists(name, null)) v.Add("Document type \"" + name + "\" already exists");
            if (!v.IsValid) return v.ToResponse();

            var entity = new EmployeeDocumentTypeModel { CreatedBy = userId, UpdatedBy = userId };
            Apply(entity, request, name);
            await _context.AddAsync(entity);
            await _context.SaveChangesAsync();
            return await GetByID(entity.Id);
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateEmployeeDocumentType request)
        {
            if (request == null) return ResponseDTO.Error("Invalid data");
            var entity = await _context.EmployeeDocumentTypes.FirstOrDefaultAsync(x => x.Id == request.Id);
            if (entity == null) return ResponseDTO.Error("Document type not found");
            var (v, name) = Validate(request);
            if (v.IsValid && await NameExists(name, request.Id)) v.Add("Document type \"" + name + "\" already exists");
            if (!v.IsValid) return v.ToResponse();

            Apply(entity, request, name);
            entity.UpdatedAt = DateTime.Now;
            entity.UpdatedBy = userId;
            await _context.SaveChangesAsync();
            return await GetByID(entity.Id);
        }

        public async Task<ResponseDTO> DeleteRequest(int id)
        {
            var entity = await _context.EmployeeDocumentTypes.FirstOrDefaultAsync(x => x.Id == id);
            if (entity == null) return ResponseDTO.Error("Document type not found");
            if (await _context.EmployeeDocuments.IgnoreQueryFilters().AnyAsync(x => x.DocumentTypeId == id))
                return ResponseDTO.Error("Document type can't be deleted because it is used in employee documents");
            _context.Remove(entity);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        private static (RequestTypeValidation, string) Validate(CreateEmployeeDocumentType r)
        {
            var v = new RequestTypeValidation();
            var name = v.Required(r.Name, "Name", 100);
            v.Range(r.AlertDaysBefore, "Alert days before expiry", 0, 365);
            return (v, name);
        }

        private static void Apply(EmployeeDocumentTypeModel e, CreateEmployeeDocumentType r, string name)
        {
            e.Name = name;
            e.RequiresExpiry = r.RequiresExpiry;
            e.AlertDaysBefore = r.AlertDaysBefore;
            e.IsMandatory = r.IsMandatory;
            e.IsActive = r.IsActive;
        }

        private Task<bool> NameExists(string value, int? exceptId)
        {
            var lower = value.ToLower();
            return _context.EmployeeDocumentTypes.AnyAsync(x => x.Name.ToLower() == lower && (exceptId == null || x.Id != exceptId));
        }

        private static System.Linq.Expressions.Expression<Func<EmployeeDocumentTypeModel, EmployeeDocumentTypeDto>> ToDto() => x => new EmployeeDocumentTypeDto
        {
            Id = x.Id,
            Name = x.Name,
            RequiresExpiry = x.RequiresExpiry,
            AlertDaysBefore = x.AlertDaysBefore,
            IsMandatory = x.IsMandatory,
            IsActive = x.IsActive,
        };
    }

    // ====================================================================== probation criteria

    public interface IProbationCriterion
    {
        Task<ResponseDTO> GetAll();
        Task<ResponseDTO> GetByID(int id);
        Task<ResponseDTO> CreateNew(int userId, CreateProbationCriterion request);
        Task<ResponseDTO> UpdateRequest(int userId, UpdateProbationCriterion request);
        Task<ResponseDTO> DeleteRequest(int id);
    }

    /// <summary>CRUD for <see cref="ProbationCriterionModel"/>. Evaluations copy name and weight, so editing never changes past evaluations.</summary>
    public class ProbationCriterionRepo : IProbationCriterion
    {
        private readonly AppDbContext _context;

        public ProbationCriterionRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ResponseDTO> GetAll()
        {
            var items = await _context.ProbationCriteria.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).Select(ToDto()).ToListAsync();
            return ResponseDTO.Succeeded("Done", items);
        }

        public async Task<ResponseDTO> GetByID(int id)
        {
            var item = await _context.ProbationCriteria.Where(x => x.Id == id).Select(ToDto()).FirstOrDefaultAsync();
            return item == null ? ResponseDTO.Error("Criterion not found") : ResponseDTO.Succeeded("Done", item);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreateProbationCriterion request)
        {
            if (request == null) return ResponseDTO.Error("Invalid data");
            var (v, name, description) = Validate(request);
            if (v.IsValid && await NameExists(name, null)) v.Add("Criterion \"" + name + "\" already exists");
            if (!v.IsValid) return v.ToResponse();

            var entity = new ProbationCriterionModel { CreatedBy = userId, UpdatedBy = userId };
            Apply(entity, request, name, description);
            await _context.AddAsync(entity);
            await _context.SaveChangesAsync();
            return await GetByID(entity.Id);
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateProbationCriterion request)
        {
            if (request == null) return ResponseDTO.Error("Invalid data");
            var entity = await _context.ProbationCriteria.FirstOrDefaultAsync(x => x.Id == request.Id);
            if (entity == null) return ResponseDTO.Error("Criterion not found");
            var (v, name, description) = Validate(request);
            if (v.IsValid && await NameExists(name, request.Id)) v.Add("Criterion \"" + name + "\" already exists");
            if (!v.IsValid) return v.ToResponse();

            Apply(entity, request, name, description);
            entity.UpdatedAt = DateTime.Now;
            entity.UpdatedBy = userId;
            await _context.SaveChangesAsync();
            return await GetByID(entity.Id);
        }

        public async Task<ResponseDTO> DeleteRequest(int id)
        {
            var entity = await _context.ProbationCriteria.FirstOrDefaultAsync(x => x.Id == id);
            if (entity == null) return ResponseDTO.Error("Criterion not found");
            if (await _context.ProbationScores.IgnoreQueryFilters().AnyAsync(x => x.CriterionId == id))
                return ResponseDTO.Error("Criterion can't be deleted because it is used in evaluations: deactivate it instead");
            _context.Remove(entity);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        private static (RequestTypeValidation, string, string) Validate(CreateProbationCriterion r)
        {
            var v = new RequestTypeValidation();
            var name = v.Required(r.Name, "Name", 100);
            var description = v.Optional(r.Description, "Description", 300);
            v.Range(r.Weight, "Weight", 1, 100);
            v.Range(r.SortOrder, "Order", 0, 999);
            return (v, name, description);
        }

        private static void Apply(ProbationCriterionModel e, CreateProbationCriterion r, string name, string description)
        {
            e.Name = name;
            e.Description = description.Length == 0 ? null : description;
            e.Weight = r.Weight;
            e.SortOrder = r.SortOrder;
            e.IsActive = r.IsActive;
        }

        private Task<bool> NameExists(string value, int? exceptId)
        {
            var lower = value.ToLower();
            return _context.ProbationCriteria.AnyAsync(x => x.Name.ToLower() == lower && (exceptId == null || x.Id != exceptId));
        }

        private static System.Linq.Expressions.Expression<Func<ProbationCriterionModel, ProbationCriterionDto>> ToDto() => x => new ProbationCriterionDto
        {
            Id = x.Id,
            Name = x.Name,
            Description = x.Description,
            Weight = x.Weight,
            SortOrder = x.SortOrder,
            IsActive = x.IsActive,
        };
    }
}

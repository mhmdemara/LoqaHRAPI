using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Dtos.RequestTypes;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.RequestTypes
{
    /// <summary>
    /// CRUD for <see cref="LoanTypeModel"/>. Rows are tenant scoped by the global query
    /// filter in AppDbContext, and SaveChanges stamps TenantId on new rows.
    /// </summary>
    public class LoanTypeRepo : ILoanType
    {
        private readonly AppDbContext _context;

        public LoanTypeRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ResponseDTO> GetAll()
        {
            try
            {
                var items = await _context.LoanType!
                    .OrderBy(x => x.Name)
                    .Select(ToDto())
                    .ToListAsync();

                return ResponseDTO.Succeeded("Done", items);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message);
            }
        }

        public async Task<ResponseDTO> GetByID(int id)
        {
            var item = await _context.LoanType!
                .Where(x => x.Id == id)
                .Select(ToDto())
                .FirstOrDefaultAsync();

            return item == null
                ? ResponseDTO.Error("Loan type not found")
                : ResponseDTO.Succeeded("Done", item);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreateLoanType request)
        {
            if (request == null)
                return ResponseDTO.Error("Invalid data");

            var v = new RequestTypeValidation();
            var name = v.Required(request.Name, "Name", 60);
            if (v.IsValid && await NameExists(name, null))
                v.Add("Loan type \"" + name + "\" already exists");
            if (request.ErpCode != null && request.ErpCode.Trim().Length > 20)
                v.Add("ERP code can't be longer than 20 characters");
            if (!v.IsValid)
                return v.ToResponse();

            try
            {
                var entity = new LoanTypeModel
                {
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userId,
                    UpdatedBy = userId
                };
                entity.Name = name;
                entity.ERPCode = string.IsNullOrWhiteSpace(request.ErpCode) ? null : request.ErpCode.Trim();

                await _context.AddAsync(entity);
                await _context.SaveChangesAsync();

                return await GetByID(entity.Id);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message);
            }
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateLoanType request)
        {
            if (request == null)
                return ResponseDTO.Error("Invalid data");

            var entity = await _context.LoanType!.FirstOrDefaultAsync(x => x.Id == request.Id);
            if (entity == null)
                return ResponseDTO.Error("Loan type not found");

            var v = new RequestTypeValidation();
            var name = v.Required(request.Name, "Name", 60);
            if (v.IsValid && await NameExists(name, request.Id))
                v.Add("Loan type \"" + name + "\" already exists");
            if (request.ErpCode != null && request.ErpCode.Trim().Length > 20)
                v.Add("ERP code can't be longer than 20 characters");
            if (!v.IsValid)
                return v.ToResponse();

            try
            {
                entity.Name = name;
                entity.ERPCode = string.IsNullOrWhiteSpace(request.ErpCode) ? null : request.ErpCode.Trim();
                entity.UpdatedAt = DateTime.Now;
                entity.UpdatedBy = userId;

                await _context.SaveChangesAsync();

                return await GetByID(entity.Id);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message);
            }
        }

        public async Task<ResponseDTO> DeleteRequest(int id)
        {
            var entity = await _context.LoanType!.FirstOrDefaultAsync(x => x.Id == id);
            if (entity == null)
                return ResponseDTO.Error("Loan type not found");

            // The foreign keys are NoAction: refuse instead of failing in the database.
            var used = new List<string>();
            if (await _context.LoanRequests!.IgnoreQueryFilters().AnyAsync(x => x.LoanTypeId == id))
                used.Add("loan requests");
            if (used.Count > 0)
                return ResponseDTO.Error("Loan type can't be deleted because it is used in " + string.Join(", ", used));

            try
            {
                _context.Remove(entity);
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded("Deleted");
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message);
            }
        }

        private Task<bool> NameExists(string value, int? exceptId)
        {
            var lower = value.ToLower();
            return _context.LoanType!.AnyAsync(x =>
                x.Name.ToLower() == lower && (exceptId == null || x.Id != exceptId));
        }

        private static System.Linq.Expressions.Expression<Func<LoanTypeModel, LoanTypeDetailsDto>> ToDto() =>
            x => new LoanTypeDetailsDto
            {
                Id = x.Id,
                Name = x.Name,
                ErpCode = x.ERPCode,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            };
    }
}

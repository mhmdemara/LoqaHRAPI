using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Dtos.RequestTypes;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.RequestTypes
{
    /// <summary>
    /// CRUD for <see cref="ExpenseTypeModel"/>. Rows are tenant scoped by the global query
    /// filter in AppDbContext, and SaveChanges stamps TenantId on new rows.
    /// </summary>
    public class ExpenseTypeRepo : IExpenseType
    {
        private readonly AppDbContext _context;

        public ExpenseTypeRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ResponseDTO> GetAll()
        {
            try
            {
                var items = await _context.ExpenseTypes!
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
            var item = await _context.ExpenseTypes!
                .Where(x => x.Id == id)
                .Select(ToDto())
                .FirstOrDefaultAsync();

            return item == null
                ? ResponseDTO.Error("Expense type not found")
                : ResponseDTO.Succeeded("Done", item);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreateExpenseType request)
        {
            if (request == null)
                return ResponseDTO.Error("Invalid data");

            var v = new RequestTypeValidation();
            var name = v.Required(request.Name, "Name", 60);
            if (v.IsValid && await NameExists(name, null))
                v.Add("Expense type \"" + name + "\" already exists");
            if (!v.IsValid)
                return v.ToResponse();

            try
            {
                var entity = new ExpenseTypeModel
                {
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userId,
                    UpdatedBy = userId
                };
                entity.Name = name;
                entity.IsImgRequired = request.IsImgRequired;

                await _context.AddAsync(entity);
                await _context.SaveChangesAsync();

                return await GetByID(entity.Id);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message);
            }
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateExpenseType request)
        {
            if (request == null)
                return ResponseDTO.Error("Invalid data");

            var entity = await _context.ExpenseTypes!.FirstOrDefaultAsync(x => x.Id == request.Id);
            if (entity == null)
                return ResponseDTO.Error("Expense type not found");

            var v = new RequestTypeValidation();
            var name = v.Required(request.Name, "Name", 60);
            if (v.IsValid && await NameExists(name, request.Id))
                v.Add("Expense type \"" + name + "\" already exists");
            if (!v.IsValid)
                return v.ToResponse();

            try
            {
                entity.Name = name;
                entity.IsImgRequired = request.IsImgRequired;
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
            var entity = await _context.ExpenseTypes!.FirstOrDefaultAsync(x => x.Id == id);
            if (entity == null)
                return ResponseDTO.Error("Expense type not found");

            // The foreign keys are NoAction: refuse instead of failing in the database.
            var used = new List<string>();
            if (await _context.ExpenseRequests!.IgnoreQueryFilters().AnyAsync(x => x.ExpenseTypeId == id))
                used.Add("expense requests");
            if (used.Count > 0)
                return ResponseDTO.Error("Expense type can't be deleted because it is used in " + string.Join(", ", used));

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
            return _context.ExpenseTypes!.AnyAsync(x =>
                x.Name.ToLower() == lower && (exceptId == null || x.Id != exceptId));
        }

        private static System.Linq.Expressions.Expression<Func<ExpenseTypeModel, ExpenseTypeDetailsDto>> ToDto() =>
            x => new ExpenseTypeDetailsDto
            {
                Id = x.Id,
                Name = x.Name,
                IsImgRequired = x.IsImgRequired,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            };
    }
}

using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Dtos.RequestTypes;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.RequestTypes
{
    /// <summary>
    /// CRUD for <see cref="TravelTypeModel"/>. Rows are tenant scoped by the global query
    /// filter in AppDbContext, and SaveChanges stamps TenantId on new rows.
    /// </summary>
    public class TravelTypeRepo : ITravelType
    {
        private readonly AppDbContext _context;

        public TravelTypeRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ResponseDTO> GetAll()
        {
            try
            {
                var items = await _context.TravelType!
                    .OrderBy(x => x.TravelTo)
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
            var item = await _context.TravelType!
                .Where(x => x.Id == id)
                .Select(ToDto())
                .FirstOrDefaultAsync();

            return item == null
                ? ResponseDTO.Error("Travel type not found")
                : ResponseDTO.Succeeded("Done", item);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreateTravelType request)
        {
            if (request == null)
                return ResponseDTO.Error("Invalid data");

            var v = new RequestTypeValidation();
            var travelTo = v.Required(request.TravelTo, "Travel destination", 60);
            var erpCode = v.Optional(request.TravelToERPCode, "ERP code", 20);
            if (v.IsValid && await NameExists(travelTo, null))
                v.Add("Travel type \"" + travelTo + "\" already exists");
            if (!v.IsValid)
                return v.ToResponse();

            try
            {
                var entity = new TravelTypeModel
                {
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userId,
                    UpdatedBy = userId
                };
                entity.TravelTo = travelTo;
                entity.TravelToERPCode = erpCode;

                await _context.AddAsync(entity);
                await _context.SaveChangesAsync();

                return await GetByID(entity.Id);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message);
            }
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateTravelType request)
        {
            if (request == null)
                return ResponseDTO.Error("Invalid data");

            var entity = await _context.TravelType!.FirstOrDefaultAsync(x => x.Id == request.Id);
            if (entity == null)
                return ResponseDTO.Error("Travel type not found");

            var v = new RequestTypeValidation();
            var travelTo = v.Required(request.TravelTo, "Travel destination", 60);
            var erpCode = v.Optional(request.TravelToERPCode, "ERP code", 20);
            if (v.IsValid && await NameExists(travelTo, request.Id))
                v.Add("Travel type \"" + travelTo + "\" already exists");
            if (!v.IsValid)
                return v.ToResponse();

            try
            {
                entity.TravelTo = travelTo;
                entity.TravelToERPCode = erpCode;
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
            var entity = await _context.TravelType!.FirstOrDefaultAsync(x => x.Id == id);
            if (entity == null)
                return ResponseDTO.Error("Travel type not found");

            // The foreign keys are NoAction: refuse instead of failing in the database.
            var used = new List<string>();
            if (await _context.TravelRequest!.IgnoreQueryFilters().AnyAsync(x => x.TravelToID == id))
                used.Add("travel requests");
            if (used.Count > 0)
                return ResponseDTO.Error("Travel type can't be deleted because it is used in " + string.Join(", ", used));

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
            return _context.TravelType!.AnyAsync(x =>
                x.TravelTo.ToLower() == lower && (exceptId == null || x.Id != exceptId));
        }

        private static System.Linq.Expressions.Expression<Func<TravelTypeModel, TravelTypeDetailsDto>> ToDto() =>
            x => new TravelTypeDetailsDto
            {
                Id = x.Id,
                TravelTo = x.TravelTo,
                TravelToERPCode = x.TravelToERPCode,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            };
    }
}

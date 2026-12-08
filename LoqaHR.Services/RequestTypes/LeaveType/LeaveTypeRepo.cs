using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Dtos.RequestTypes;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.RequestTypes
{
    /// <summary>
    /// CRUD for <see cref="LeaveTypeModel"/>. Rows are tenant scoped by the global query
    /// filter in AppDbContext, and SaveChanges stamps TenantId on new rows.
    /// </summary>
    public class LeaveTypeRepo : ILeaveType
    {
        private readonly AppDbContext _context;

        public LeaveTypeRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ResponseDTO> GetAll()
        {
            try
            {
                var items = await _context.LeaveTypes!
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
            var item = await _context.LeaveTypes!
                .Where(x => x.Id == id)
                .Select(ToDto())
                .FirstOrDefaultAsync();

            return item == null
                ? ResponseDTO.Error("Leave type not found")
                : ResponseDTO.Succeeded("Done", item);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreateLeaveType request)
        {
            if (request == null)
                return ResponseDTO.Error("Invalid data");

            var v = new RequestTypeValidation();
            var name = v.Required(request.Name, "Name", 60);
            v.Range(request.PayEvery, "Every (years)", 0, 100);
            v.Range(request.Days, "Days", 0, 365);
            v.Defined(request.Gender, "Gender");
            v.Range(request.TakeAfter, "Take vacation after", 0, 3650);
            var erpCode = v.Optional(request.ERPCode, "ERP code", 60);
            if (v.IsValid && await NameExists(name, null))
                v.Add("Leave type \"" + name + "\" already exists");
            if (!v.IsValid)
                return v.ToResponse();

            try
            {
                var entity = new LeaveTypeModel
                {
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    CreatedBy = userId,
                    UpdatedBy = userId
                };
                entity.Name = name;
                entity.IsImgRequired = request.IsImgRequired;
                entity.WorkingDaysOnly = request.WorkingDaysOnly;
                entity.DependsOnWorkingDays = request.DependsOnWorkingDays;
                entity.PayEvery = request.PayEvery;
                entity.Days = request.Days;
                entity.Gender = request.Gender ?? UserGenderAll.All;
                entity.TakeAfter = request.TakeAfter;
                entity.ERPCode = erpCode;

                await _context.AddAsync(entity);
                await _context.SaveChangesAsync();

                return await GetByID(entity.Id);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message);
            }
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateLeaveType request)
        {
            if (request == null)
                return ResponseDTO.Error("Invalid data");

            var entity = await _context.LeaveTypes!.FirstOrDefaultAsync(x => x.Id == request.Id);
            if (entity == null)
                return ResponseDTO.Error("Leave type not found");

            var v = new RequestTypeValidation();
            var name = v.Required(request.Name, "Name", 60);
            v.Range(request.PayEvery, "Every (years)", 0, 100);
            v.Range(request.Days, "Days", 0, 365);
            v.Defined(request.Gender, "Gender");
            v.Range(request.TakeAfter, "Take vacation after", 0, 3650);
            var erpCode = v.Optional(request.ERPCode, "ERP code", 60);
            if (v.IsValid && await NameExists(name, request.Id))
                v.Add("Leave type \"" + name + "\" already exists");
            if (!v.IsValid)
                return v.ToResponse();

            try
            {
                entity.Name = name;
                entity.IsImgRequired = request.IsImgRequired;
                entity.WorkingDaysOnly = request.WorkingDaysOnly;
                entity.DependsOnWorkingDays = request.DependsOnWorkingDays;
                entity.PayEvery = request.PayEvery;
                entity.Days = request.Days;
                entity.Gender = request.Gender ?? UserGenderAll.All;
                entity.TakeAfter = request.TakeAfter;
                entity.ERPCode = erpCode;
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
            var entity = await _context.LeaveTypes!.FirstOrDefaultAsync(x => x.Id == id);
            if (entity == null)
                return ResponseDTO.Error("Leave type not found");

            // The foreign keys are NoAction: refuse instead of failing in the database.
            var used = new List<string>();
            if (await _context.LeaveRequests!.IgnoreQueryFilters().AnyAsync(x => x.LeaveTypeId == id))
                used.Add("leave requests");
            if (await _context.LeaveTracker!.IgnoreQueryFilters().AnyAsync(x => x.LeaveTypeId == id))
                used.Add("leave balances");
            if (await _context.LeaveJourLines!.IgnoreQueryFilters().AnyAsync(x => x.LeaveTypeId == id))
                used.Add("leave journal lines");
            if (await _context.Users!.IgnoreQueryFilters().AnyAsync(x => x.LeaveTypeId == id))
                used.Add("employees");
            if (used.Count > 0)
                return ResponseDTO.Error("Leave type can't be deleted because it is used in " + string.Join(", ", used));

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
            return _context.LeaveTypes!.AnyAsync(x =>
                x.Name.ToLower() == lower && (exceptId == null || x.Id != exceptId));
        }

        private static System.Linq.Expressions.Expression<Func<LeaveTypeModel, LeaveTypeDetailsDto>> ToDto() =>
            x => new LeaveTypeDetailsDto
            {
                Id = x.Id,
                Name = x.Name,
                IsImgRequired = x.IsImgRequired,
                WorkingDaysOnly = x.WorkingDaysOnly,
                DependsOnWorkingDays = x.DependsOnWorkingDays,
                PayEvery = x.PayEvery,
                Days = x.Days,
                Gender = x.Gender,
                TakeAfter = x.TakeAfter,
                ERPCode = x.ERPCode,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            };
    }
}

using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.Permission;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.Permission
{
    public class PermissionTypeRepo : IPermissionType
    {
        private readonly AppDbContext _context;

        public PermissionTypeRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ResponseDTO> GetAll()
        {

            try
            {
                var requests = await _context.PermissionType!
                .Select(x => new PermissionTypeDto
                {
                    Id = x.Id,
                    MaxPerMonth = x.MaxPerMonth,
                    MaxPerRequest = x.MaxPerRequest,
                    MaxPerYear = x.MaxPerYear,
                    Name = x.Name
                }).ToListAsync();

                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }


        public async Task<ResponseDTO> GetByID(int recID)
        {
            var _result = await _context.PermissionType!
                 .Where(x => x.Id == recID)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
            return ResponseDTO.Succeeded(_data: _result);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreatePermissionType request)
        {

            try
            {
                var PermissionRequest = new PermissionTypeModel
                {
                    MaxPerMonth = request.MaxPerMonth,
                    MaxPerRequest = request.MaxPerRequest,
                    MaxPerYear = request.MaxPerYear,
                    Name = request.Name,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };


                await _context.AddAsync(PermissionRequest);

                await _context.SaveChangesAsync();

                return ResponseDTO.Succeeded("Done", request);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task DeleteRequest(int requestId)
        {
            var request = await _context.PermissionType!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            _context.Remove(request);
            await _context.SaveChangesAsync();
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdatePermissionType reqModel)
        {
            var request = await _context.PermissionType.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.Name = reqModel.Name;
            request.MaxPerMonth = reqModel.MaxPerMonth;
            request.MaxPerYear = reqModel.MaxPerYear;
            request.MaxPerRequest = reqModel.MaxPerRequest;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded("Done", request);

        }

    }
}

using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Dtos.Permission;
using LoqaHR.Dtos.Visit;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.MobileAppSetup
{
    public class MobileAppSetupRepo : IMobileAppSetup
    {
        private readonly AppDbContext _context;

        public MobileAppSetupRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ResponseDTO> GetAll()
        {

            try
            {
                bool showIt = false;
                var _data = new MobileAppSetupDTO
                {
                    ShowLeave = true,
                    ShowTodoList = true,
                    ShowPendingWorkflow = true,
                    ShowPermission = true,
                    ShowResign = true,
                    ShowClearance = true,
                    ShowTravel = true,
                    ShowReentryVisa = true,
                    ShowBankInstallation = true,
                    ShowLoan = showIt,                   
                    ShowTraining = showIt,
                    ShowClients = showIt,
                    ShowExpenses = showIt,
                    ShowRecipt = showIt,
                    ShowTransfer = showIt
                };

                return ResponseDTO.Succeeded("Done", _data);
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

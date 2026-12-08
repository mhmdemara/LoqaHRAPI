using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.HRModels;
using LoqaHR.Dtos.WorkerExperience;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.WorkerExperience
{
    public class WorkerExperienceRepo : IWorkerExperience
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;

        public WorkerExperienceRepo(AppDbContext context,
            INotification notification)
        {
            _context = context;
            _notification = notification;
        }
        public async Task<ResponseDTO> GetWorkerExperienceRequests(int userId)
        {
            try
            {
                var requests = await _context.HRMWorkerExperience!
                .Where(x => x.UserId == userId)
                .Include(x => x.User)
                .Select(request => new HRMWorkerExperienceDto
                {
                    AllowContactEmployer = request.AllowContactEmployer,
                    EmployerLocation = request.EmployerLocation,
                    EmployerName = request.EmployerName,
                    EmployerPosition = request.EmployerPosition,
                    Phone = request.Phone,
                    URL = request.URL,
                    Id = request.Id,
                    StartDate = request.StartDate.ToString("dd/MM/yyyy"),
                    EndDate = request.EndDate.ToString("dd/MM/yyyy"),
                    Note = request.Note,
                    WorkerName = request.User.GetFullName(),
                    CreatedOn = request.CreatedAt.ToString("dd/MM/yyy HH:mm")
                }).ToListAsync();

                return new ResponseDTO
                {
                    IsSuccess = true,
                    Data = requests
                };
            }
            catch (Exception ex)
            {
                return new ResponseDTO
                {
                    Message = ex.Message + " " + ex.StackTrace
                };
            }
        }
        public async Task<ResponseDTO> CreateWorkerExperienceRequest(int userId, CreateWorkerExperienceRequest request)
        {
            try
            {
                var WorkerExperienceRequest = new HRMWorkerExperienceModel
                {
                    StartDate = DateTime.ParseExact(request.StartDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    EndDate = DateTime.ParseExact(request.EndDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    EmployerPosition = request.EmployerPosition,
                    Phone = request.Phone,
                    URL = request.URL,
                    AllowContactEmployer = request.AllowContactEmployer,
                    EmployerLocation = request.EmployerLocation,
                    EmployerName = request.EmployerName,
                    Note = request.Note,
                    UserId = userId,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                };
                await _context.AddAsync(WorkerExperienceRequest);
                await _context.SaveChangesAsync();
                await _notification.PostLeaveRequest(userId, NotiTypeEnum.Common);
                return new ResponseDTO
                {
                    IsSuccess = true
                };
            }
            catch (Exception ex)
            {
                return new ResponseDTO
                {
                    Message = ex.Message + " " + ex.StackTrace
                };
            }
        }
        public async Task<ResponseDTO> UpdateWorkerExperienceRequest(int userId, UpdateWorkerExperienceRequest request)
        {
            var _Rec = await _context.HRMWorkerExperience.FindAsync(request.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }
            _Rec.StartDate = DateTime.ParseExact(request.StartDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            _Rec.EndDate = DateTime.ParseExact(request.EndDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            _Rec.Note = request.Note;
            _Rec.EmployerPosition = request.EmployerPosition;
            _Rec.Phone = request.Phone;
            _Rec.URL = request.URL;
            _Rec.AllowContactEmployer = request.AllowContactEmployer;
            _Rec.EmployerLocation = request.EmployerLocation;
            _Rec.EmployerName = request.EmployerName;
            //_Rec.UserId = userId;
            _Rec.UpdatedBy = userId;
            _Rec.UpdatedAt = DateTime.Now;
            _context.Update(_Rec);
            await _context.SaveChangesAsync();
            return new ResponseDTO
            {
                IsSuccess = true,
            };
        }

        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.HRMWorkerExperience!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            _context.Remove(request);
            await _context.SaveChangesAsync();
            return new ResponseDTO
            {
                IsSuccess = true,
            };
        }

        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.HRMWorkerExperience!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }
    }
}

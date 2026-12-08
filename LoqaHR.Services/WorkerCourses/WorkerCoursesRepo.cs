using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.HRModels;
using LoqaHR.Dtos;
using LoqaHR.Dtos.WorkerCourses;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.WorkerCourses
{
    public class WorkerCoursesRepo : IWorkerCourses
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;

        public WorkerCoursesRepo(AppDbContext context,
            INotification notification)
        {
            _context = context;
            _notification = notification;
        }
        public async Task<ResponseDTO> GetWorkerCoursesRequests(int userId)
        {
            try
            {
                var requests = await _context.HRMWorkerCourses!
                .Where(x => x.UserId == userId)
                .Include(x => x.User)
                .Include(x => x.Courses)
                .Select(x => new WorkerCoursesRequestDto
                {
                    Id = x.Id,
                    WorkerName = x.User.GetFullName(),
                    CourseName = x.Courses.Description,
                    StartDate = x.StartDate.ToString("dd/MM/yyyy"),
                    EndDate = x.EndDate.ToString("dd/MM/yyyy"),
                    Description = x.Description,
                    Location = x.Location,
                    CreatedOn = x.CreatedAt.ToString("dd/MM/yyyy HH:mm")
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
        public async Task<ResponseDTO> CreateWorkerCoursesRequest(int userId, CreateWorkerCoursesRequest request)
        {

            try
            {
                var WorkerCoursesRequest = new HRMWorkerCoursesModel
                {
                    CourseId = request.CourseId,
                    Description = request.Description,
                    Location = request.Location,
                    EndDate = DateTime.ParseExact(request.EndDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    StartDate = DateTime.ParseExact(request.StartDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    UserId = userId,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                };


                await _context.AddAsync(WorkerCoursesRequest);

                await _context.SaveChangesAsync();

                await _notification.PostLeaveRequest(userId, NotiTypeEnum.Training);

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

       

        public async Task<ResponseDTO> UpdateWorkerCoursesRequest(int userId, UpdateWorkerCoursesRequest reqModel)
        {
            var request = await _context.HRMWorkerCourses.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.CourseId = reqModel.CourseId;
            request.Description = reqModel.Description;
            request.Location = reqModel.Location;
            request.EndDate = DateTime.ParseExact(reqModel.EndDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            request.StartDate = DateTime.ParseExact(reqModel.StartDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            request.UserId = userId;
            request.UpdatedBy = userId;
            request.UpdatedAt = DateTime.Now;

            _context.Update(request);
            await _context.SaveChangesAsync();

            return new ResponseDTO
            {
                IsSuccess = true,
            };

        }

        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.HRMWorkerCourses!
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
            return await _context.HRMWorkerCourses!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        

        public async Task<List<DropDownListDto>> GetCourses()
        {
            return await _context.HRMCourses
                .Select(x => new DropDownListDto
                { Id = x.Id, Name = x.Description })
                .ToListAsync();
        }

    }
}

using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Customers;
using LoqaHR.Dtos.Visit;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Visit
{
    public class VisitService : IVisit
    {
        private readonly AppDbContext _context;

        public VisitService(AppDbContext context)
        {
            _context = context;
        }
        public async Task<ResponseDTO> Create(int userId, CreateVisitRequest request, IFormFile file)
        {
            var attendance = await _context.Attendances.Where(x => x.EmployeeId == userId && x.CreatedAt.Date == DateTime.Now.Date)
                .Include(x => x.Employee)
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (attendance == null)
                return new ResponseDTO
                {
                    Message = "Attendance not created"
                };

            if (request.ClientId != null && !await _context.Clients.AnyAsync(x => x.Id == request.ClientId.Value))
                return new ResponseDTO
                {
                    Message = "Invalid client Id"
                };

            var filePath = await SaveVisitImage(attendance.Employee.UserName, file);

            VisitModel visit = new VisitModel
            {
                AttendanceId = attendance.Id,
                Address = request.Address,
                UpdatedAt = DateTime.Now,
                CreatedAt = DateTime.Now,
                CreatedBy = userId,
                ImgUrl = filePath,
                ClientId = request.ClientId,
                Latitude = request.Latitude ?? 0,
                Longitude = request.Longitude ?? 0,
                Remarks = request.Remarks,
            };

            await _context.AddAsync(visit);
            await _context.SaveChangesAsync();

            return new ResponseDTO
            {
                IsSuccess = true
            };

        }


        private async Task<string> SaveVisitImage(string userName, IFormFile file)
        {
            string folderName = $"Visits/{userName}/";
            //string webRootPath = _hostingEnvironment.WebRootPath;
            var newPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", folderName);
           // string newPath = Path.Combine(webRootPath, folderName);
            if (!Directory.Exists(newPath))
            {
                Directory.CreateDirectory(newPath);
            }
            string extention = Path.GetExtension(file.FileName);
            string fileName = userName + DateTime.Now.Ticks + extention;
            string fullPath = Path.Combine(newPath, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return folderName + fileName;
        }
    }
}

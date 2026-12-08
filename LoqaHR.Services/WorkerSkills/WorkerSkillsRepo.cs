using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.HRModels;
using LoqaHR.Dtos;
using LoqaHR.Dtos.WorkerSkills;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.WorkerSkills
{
    public class WorkerSkillsRepo : IWorkerSkills
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;

        public WorkerSkillsRepo(AppDbContext context,
            INotification notification)
        {
            _context = context;
            _notification = notification;
        }

        public async Task<ResponseDTO> CreateWorkerSkillsRequest(int userId, CreateWorkerSkillsRequest request)
        {

            try
            {
                var WorkerSkillsRequest = new HRMWorkerSkillsModel
                {
                    UserId = userId,
                    CertifierId = request.CertifierId,
                    RatingLevelExaminerID = request.RatingLevelExaminerID,
                    RatingLevelId = request.RatingLevelId,
                    SkillID = request.SkillID,
                    RatingLevelType = request.RatingLevelType,
                    Experience = request.Experience,
                    IsCertified = request.IsCertified,
                    RatingLevelDate = DateTime.ParseExact(request.RatingLevelDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                };


                await _context.AddAsync(WorkerSkillsRequest);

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

        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.HRMWorkerSkills!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            _context.Remove(request);
            await _context.SaveChangesAsync();
            return new ResponseDTO
            {
                IsSuccess = true,
            };
        }

        public async Task<ResponseDTO> UpdateWorkerSkillsRequest(int userId, UpdateWorkerSkillsRequest reqModel)
        {
            var request = await _context.HRMWorkerSkills.FindAsync(reqModel.ID);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }
            request.UserId = userId;
            request.CertifierId = request.CertifierId;
            request.RatingLevelExaminerID = request.RatingLevelExaminerID;
            request.RatingLevelId = request.RatingLevelId;
            request.SkillID = request.SkillID;
            request.RatingLevelType = request.RatingLevelType;
            request.Experience = request.Experience;
            request.IsCertified = request.IsCertified;
            request.RatingLevelDate = DateTime.ParseExact(reqModel.RatingLevelDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return new ResponseDTO
            {
                IsSuccess = true,
            };

        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.HRMWorkerSkills!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> GetWorkerSkillsRequests(int userId)
        {

            var users = await _context.Users
                .Select(x => new AppUser { Id = x.Id, FirstName = x.FirstName, LastName = x.LastName })
                .ToListAsync();

            try
            {
                var requests = await _context.HRMWorkerSkills!
                .Where(x => x.UserId == userId)
                .Include(x => x.RatingLevel)
                .Include(x => x.Skill)
                .Include(x => x.CertifierUser)
                .Include(x => x.RatingLevelExaminer)
                .Select(x => new WorkerSkillsRequestDto
                {
                    Id = x.Id,
                     Certifier = x.CertifierUser.GetFullName(),
                    RatingLevelDate = x.RatingLevelDate.ToString("dd/MM/yyyy"),
                    Experience = x.Experience ,
                    IsCertified = x.IsCertified,
                    Person = x.User.GetFullName(),
                    RatingLevel = x.RatingLevel.Name,
                    RatingLevelExaminer = x.RatingLevelExaminer.GetFullName() ,
                    RatingLevelType = x.RatingLevelType.ToString() ,
                    Skill = x.Skill.Name ,
                    CreatedOn = x.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    CreatedBy = x.CreatedBy.ToString()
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

        public async Task<List<DropDownListDto>> GetSkills()
        {
            return await _context.HRMSkills
                .Select(x => new DropDownListDto
                { Id = x.Id, Name = x.Name })
                .ToListAsync();
        }

        public async Task<List<DropDownListDto>> GetRatingLevel()
        {
            return await _context.HRMRatingLevel
                .Select(x => new DropDownListDto
                { Id = x.Id, Name = x.Name })
                .ToListAsync();
        }
    }
}

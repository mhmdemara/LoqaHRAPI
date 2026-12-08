using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.HRModels;
using LoqaHR.Dtos;
using LoqaHR.Dtos.WorkerEducation;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.WorkerEducation
{
    public class WorkerEducationRepo : IWorkerEducation
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;

        public WorkerEducationRepo(AppDbContext context,
            INotification notification)
        {
            _context = context;
            _notification = notification;
        }
        public async Task<ResponseDTO> GetWorkerEducationRequests(int userId)
        {
            try
            {
                var requests = await _context.HRMWorkerEducation!
                .Where(x => x.UserId == userId)
                .Include(x => x.User)
                .Include(x => x.EducationLevel)
                .Select(request => new WorkerEducationRequestDto
                {
                    Id = request.Id,
                    CreditBasis = request.CreditBasis.ToString(),
                    StartDate = request.StartDate.ToString("dd/MM/yyyy"),
                    CreditsCompleted = request.CreditsCompleted,
                    CreditsEarned = request.CreditsEarned,
                    CreditsNeeded = request.CreditsNeeded,
                    Description = request.Description,
                    Duration = request.Duration,
                    DurationUnit = request.DurationUnit.ToString(),
                    EducationDiscipline = request.EducationDiscipline,
                    EducationLevel = request.EducationLevel.Description,
                    EndDate = request.EndDate.ToString("dd/MM/yyyy"),
                    Notes = request.Notes,
                    GradePointAverage = request.GradePointAverage,
                    GradeScale = request.GradeScale,
                    SecondaryEmphasis = request.SecondaryEmphasis,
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
        public async Task<ResponseDTO> CreateWorkerEducationRequest(int userId, CreateWorkerEducationRequest request)
        {

            try
            {
                var WorkerEducationRequest = new HRMWorkerEducationModel
                {
                    CreditBasis = request.CreditBasis,
                    StartDate = DateTime.ParseExact(request.StartDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    CreditsCompleted = request.CreditsCompleted,
                    CreditsEarned = request.CreditsEarned,
                    CreditsNeeded = request.CreditsNeeded,
                    Description = request.Description,
                    Duration = request.Duration,
                    DurationUnit = request.DurationUnit,
                    EducationDiscipline = request.EducationDiscipline,
                    EducationLevelId = request.EducationLevelId,
                    EndDate = DateTime.ParseExact(request.EndDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    Notes = request.Notes,
                    GradePointAverage = request.GradePointAverage,
                    GradeScale = request.GradeScale,
                    SecondaryEmphasis = request.SecondaryEmphasis,
                    UserId = userId,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                };


                await _context.AddAsync(WorkerEducationRequest);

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



        public async Task<ResponseDTO> UpdateWorkerEducationRequest(int userId, UpdateWorkerEducationRequest request)
        {
            var _Rec = await _context.HRMWorkerEducation.FindAsync(request.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }
            _Rec.CreditBasis = request.CreditBasis;
            _Rec.StartDate = DateTime.ParseExact(request.StartDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            _Rec.CreditsCompleted = request.CreditsCompleted;
            _Rec.CreditsEarned = request.CreditsEarned;
            _Rec.CreditsNeeded = request.CreditsNeeded;
            _Rec.Description = request.Description;
            _Rec.Duration = request.Duration;
            _Rec.DurationUnit = request.DurationUnit;
            _Rec.EducationDiscipline = request.EducationDiscipline;
            _Rec.EducationLevelId = request.EducationLevelId;
            _Rec.EndDate = DateTime.ParseExact(request.EndDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            _Rec.Notes = request.Notes;
            _Rec.GradePointAverage = request.GradePointAverage;
            _Rec.GradeScale = request.GradeScale;
            _Rec.SecondaryEmphasis = request.SecondaryEmphasis;
            _Rec.UserId = userId;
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
            var request = await _context.HRMWorkerEducation!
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
            return await _context.HRMWorkerEducation!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }



        public async Task<List<DropDownListDto>> GetEducation()
        {
            return await _context.HRMEducationLevel
                .Select(x => new DropDownListDto
                { Id = x.Id, Name = x.Description })
                .ToListAsync();
        }

    }
}

using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos.WorkerRelatives;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.Relatives
{
    public class RelativesRepo : IRelatives
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IWorkflowEngineService _workflowEngine;

        public RelativesRepo(AppDbContext context,
            INotification notification,
            IWorkflowEngineService workflowEngine)
        {
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
        }

        public async Task<ResponseDTO> CreateRequest(int userId, CreateRelativesRequest request)
        {

            try
            {
                var NewRec = new RelativesRequestModel
                {
                    UserId = userId,
                    RelativeBirthDate = DateTime.ParseExact(request.ToString(), "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    Nationality = request.RelativeNationality,
                    ProfessionType = request.ProfessionType,
                    RelationType = request.WorkerRelationType,
                    Gender = request.Gender,
                    Name = request.RelativeName,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };


                await _context.AddAsync(NewRec);

                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync("RelativesRequests", NewRec.Id, userId, null);
                await _notification.SendPushNotification(userId, "Relatives request is submitted by", NotiTypeEnum.Training); // remember to update 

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
            var request = await _context.Relatives!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            // if (request.WorkflowState == WorkflowState.PendingApproval)
            {
                _context.Remove(request);
                await _context.SaveChangesAsync();
                return new ResponseDTO
                {
                    IsSuccess = true,
                };
            }
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateRelativesRequest reqModel)
        {
            var request = await _context.Relatives.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.RelativeBirthDate = DateTime.ParseExact(reqModel.RelativeBirthDate.ToString(), "dd/MM/yyyy", CultureInfo.InvariantCulture);
            request.Nationality = reqModel.RelativeNationality;
            request.RelationType = reqModel.WorkerRelationType;
            request.Name = reqModel.RelativeName;
            request.ProfessionType = reqModel.ProfessionType;
            request.Gender = reqModel.Gender;
            request.UpdatedBy = userId;
            request.UpdatedAt = DateTime.Now;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return new ResponseDTO
            {
                IsSuccess = true,
            };

        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.MZYExitVisa!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> GetRequests(int userId)
        {

            var users = await _context.Users
                .Select(x => new AppUser { Id = x.Id, FirstName = x.FirstName, LastName = x.LastName })
                .ToListAsync();

            try
            {
                var requests = await _context.Relatives!
                .Where(x => x.UserId == userId)
                .Select(x => new RelativesRequestDto
                {
                    Id = x.Id,
                    RelativeBirthDate = x.RelativeBirthDate.ToString("dd/MM/yyyy"),
                    RelativeNationality = x.Nationality,
                    ProfessionType = x.ProfessionType,
                    WorkerRelationType = x.RelationType.ToString(),
                    Gender = x.Gender.ToString(),
                    RelativeName = x.Name,
                    CreatedAt = DateTime.Now.ToString("dd/MM/yyy HH:mm"),
                    UpdatedAt = DateTime.Now.ToString("dd/MM/yyy HH:mm"),
                    CreatedOn = x.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = x.ApprovedBy.ToString(),
                    ApprovedOn = x.ApprovedOn != null ? x.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",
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

    }
}

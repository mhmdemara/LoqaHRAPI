using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Dtos;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Permission;
using LoqaHR.Dtos.Training;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Auth;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.Training
{
    public class TrainingRepo : ITraining
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;
        private readonly IWorkflowEngineService _workflowEngine;
        private readonly IAuthentication _authentication;

        public TrainingRepo(AppDbContext context,
            INotification notification,
            IWorkflowEngineService workflowEngine,
            IAuthentication authentication)
        {
            _context = context;
            _notification = notification;
            _workflowEngine = workflowEngine;
            _authentication = authentication;
        }

        public async Task<ResponseDTO> GetRequestById(int RequestID, int userId = 0)
        {
            try
            {

                var requests = await _context.TrainingRequest
                                     .Where(x => x.Id == RequestID)
                                     .Include(x => x.User)
                                     .Select(x => new
                                     {
                                         rec = x,
                                         Workflow = _context.WorkflowInstances
                                             .Where(w => w.TargetEntity == WorkFlowTypeName.TrainingRequests && w.TargetEntityId == x.Id)
                                             .Select(w => new
                                             {
                                                 Instance = w,
                                                 Steps = w.Steps.ToList()
                                             })
                                             .FirstOrDefault()
                                     })
                                     .FirstOrDefaultAsync();



                if (requests == null)
                    return ResponseDTO.Error("Can not found this Record!!!");
                /*if (userId != 0)
                {
                    if (requests.rec.UserId != userId)
                        return ResponseDTO.Error("You can not see this Record!!!");
                }*/
                var steps = requests.Workflow?.Steps
                         .Select(s => new StepsDto
                         {
                             Id = s.StepId,

                             AssignedToUserId = s.AssignedToUserId,
                             AssignedToUserName = s.AssignedToUserId == null ? (s.AssignedRole ?? "HR") : _authentication.GetUserNameById(s.AssignedToUserId.Value),
                             RequesterUserId = s.RequesterUserId,
                             RequesterUserName = _authentication.GetUserNameById(s.RequesterUserId),
                             Comment = s.Comment,
                             ActionDate = s.ActionDate,
                             Status = s.Status
                         }).ToList();

                var results = new FirstTrainingRequestDto
                {
                    Id = requests.rec.Id,
                    WorkerCodeID = requests.rec.User != null ? requests.rec.User.UniqueId : "",
                    WorkerName = requests.rec.User != null ? requests.rec.User.FirstName : "",
                    TransDate = requests.rec.TransDate.ToString("dd/MM/yyyy"),
                    CourseName = requests.rec.CourseName,
                    TrainerName = requests.rec.TrainerName,
                    TrainingType = requests.rec.TrainingType.Name,
                    Comments = requests.rec.Comments,
                    Status = requests.rec.Status.ToString(),
                    CreatedOn = requests.rec.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = requests.rec.ApprovedBy.ToString(),
                    ApprovedOn = requests.rec.ApprovedOn != null ? requests.rec.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",

                    // Additional fields
                    Steps = steps?.ToList()
                };

                return ResponseDTO.Succeeded("Done", results);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> CreateTrainingRequest(int userId, CreateTrainingRequest request)
        {

            try
            {
                var trainingRequest = new TrainingRequestModel
                {
                    UserId = userId,
                    TransDate = DateTime.ParseExact(request.TransDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    TrainingTypeID = request.TrainingTypeID,
                    TrainerName = request.TrainerName,
                    CourseName = request.CourseName,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    Comments = request.Comments,
                    Status = RequestStatus.Pending,
                };


                await _context.AddAsync(trainingRequest);

                await _context.SaveChangesAsync();

                var instance = await _workflowEngine.StartWorkflowAsync(WorkFlowTypeName.TrainingRequests, trainingRequest.Id, userId, null);
                await _notification.SendPushNotification(userId, "Training request is submitted by", NotiTypeEnum.Training); // remember to update 
                return ResponseDTO.Succeeded(_data: request);

            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task DeleteRequest(int requestId)
        {
            var request = await _context.TrainingRequest!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            _context.Remove(request);
            await _context.SaveChangesAsync();
        }

        public async Task<ResponseDTO> UpdateTrainingRequest(int userId, UpdateTrainingRequest reqModel)
        {
            var request = await _context.TrainingRequest.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.TransDate = DateTime.ParseExact(reqModel.TransDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            request.TrainingTypeID = reqModel.TrainingTypeID;
            request.TrainerName = request.TrainerName;
            request.CourseName = request.CourseName;
            request.UpdatedAt = DateTime.Now;
            request.Comments = reqModel.Comments;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: request);

        }
        public async Task<int?> GetLastRequestId(int userId)
        {
            return await _context.TrainingRequest!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }

        public async Task<ResponseDTO> GetTrainingRequests(int userId)
        {

            //var users = await _context.Users
            //    .Select(x => new AppUser { Id = x.Id, FirstName = x.FirstName, LastName = x.LastName })
            //    .ToListAsync();

            try
            {
                var requests = await _context.TrainingRequest!
                .Where(x => x.UserId == userId || userId == 0)
                .Include(x => x.TrainingType)
                .Include(x => x.User)
                .Select(x => new TrainingRequestDto
                {
                    Id = x.Id,
                    WorkerCodeID = x.User != null ? x.User.UniqueId : "",
                    WorkerName = x.User != null ? x.User.FirstName : "",
                    TransDate = x.TransDate.ToString("dd/MM/yyyy"),
                    CourseName = x.CourseName,
                    TrainerName = x.TrainerName,
                    TrainingType = x.TrainingType.Name,
                    //Comments = x.Comments,
                    Status = x.Status.ToString(),
                    CreatedOn = x.CreatedAt.ToString("dd/MM/yyy HH:mm"),
                    ApprovedBy = x.ApprovedBy.ToString(),
                    ApprovedOn = x.ApprovedOn != null ? x.ApprovedOn.Value.ToString("dd/MM/yyyy") : "-",
                }).ToListAsync();

                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> GetTrainingTypes()
        {
            var requests = await _context.TrainingType
                .Select(x => new DropDownListDto
                { Id = x.Id, Name = x.Name })
                .ToListAsync();
            return ResponseDTO.Succeeded("Done", requests);
        }
    }
}

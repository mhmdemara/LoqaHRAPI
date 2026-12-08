using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.HRModels;
using LoqaHR.Dtos;
using LoqaHR.Dtos.WorkerCertificate;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.WorkerCertificate
{
    public class WorkerCertificateRepo : IWorkerCertificate
    {

        private readonly AppDbContext _context;
        private readonly INotification _notification;

        public WorkerCertificateRepo(AppDbContext context,
            INotification notification)
        {
            _context = context;
            _notification = notification;
        }

        public async Task<ResponseDTO> GetWorkerCertificateRequests(int userId)
        {
            try
            {
                var requests = await _context.HRMWorkerCertificate!
                .Where(x => x.UserId == userId)
                .Include(x => x.User)
                .Include(x => x.CertificateType)
                .Select(request => new WorkerCertificateRequestDto
                {
                    Id = request.Id,
                    CertificateType = request.CertificateType.Name,
                    IssueDate = request.IssueDate.ToString("dd/MM/yyyy"),
                    ExpirationDate = request.ExpirationDate.ToString("dd/MM/yyyy"),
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
        public async Task<ResponseDTO> CreateWorkerCertificateRequest(int userId, CreateWorkerCertificateRequest request)
        {

            try
            {
                var WorkerCertificateRequest = new HRMWorkerCertificateModel
                {
                    CertificateTypeID = request.CertificateTypeID,
                    IssueDate = DateTime.ParseExact(request.IssueDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    ExpirationDate = DateTime.ParseExact(request.ExpirationDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    Note = request.Note,
                    UserId = userId,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                };


                await _context.AddAsync(WorkerCertificateRequest);

                await _context.SaveChangesAsync();

                await _notification.PostLeaveRequest(userId, NotiTypeEnum.WorkerCertificate);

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
        public async Task<ResponseDTO> UpdateWorkerCertificateRequest(int userId, UpdateWorkerCertificateRequest request)
        {
            var _Rec = await _context.HRMWorkerCertificate.FindAsync(request.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            _Rec.CertificateTypeID = request.CertificateTypeID;
            _Rec.IssueDate = DateTime.ParseExact(request.IssueDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            _Rec.ExpirationDate = DateTime.ParseExact(request.ExpirationDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            _Rec.Note = request.Note;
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
            var request = await _context.HRMWorkerCertificate!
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
            return await _context.HRMWorkerCertificate!
                 .Where(x => x.UserId == userId)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
        }



        public async Task<List<DropDownListDto>> GetCertificateType()
        {
            return await _context.HRMCertificateType
                .Select(x => new DropDownListDto
                { Id = x.Id, Name = x.Name })
                .ToListAsync();
        }

    }
}

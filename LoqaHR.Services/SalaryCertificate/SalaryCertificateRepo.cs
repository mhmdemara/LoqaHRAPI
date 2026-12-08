using LoqaHR.ERPIntegration.Interfaces;
using LoqaHR.ERPIntegration.Model;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Dtos;
using LoqaHR.Dtos.SalaryCertificate;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.SalaryCertificate
{
    public class SalaryCertificateRepo : ISalaryCertificate
    {
        private readonly AppDbContext _context;
        private readonly IERPSrvs RequestSrvs;

        public SalaryCertificateRepo(AppDbContext context, IERPSrvs _RequestSrvs)
        {
            _context = context;
            RequestSrvs = _RequestSrvs;
        }

        public async Task<ResponseDTO> GetAll(int userId)
        {

            try
            {
                var requests = await _context.SalaryCertificate!.Include(s => s.CertificateType).Include(u => u.AppUser).Where(c => c.UserId == userId || userId == 0)
                .Select(x => new SalaryCertificateDto
                {
                    Id = x.Id,

                    WorkerCodeID = x.AppUser != null ? x.AppUser.UniqueId : "",
                    WorkerName = x.AppUser != null ? x.AppUser.FirstName : "",
                    LetterTypeName = x.CertificateType.Name,
                    ToWhom = x.ToWhom,
                    TransDate = x.TransDate,
                    WithSalary = x.WithSalary,
                    UserName = x.AppUser.EmplyeeName
                }).ToListAsync();

                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> GetPendding()
        {

            try
            {
                var requests = await _context.SalaryCertificate!.Include(s => s.CertificateType).Include(u => u.AppUser).Where(c => c.Integrated == false)
                .Select(x => new CreateLetterRequestDTO
                {
                    UserId = x.UserId,
                    ToWhom = x.ToWhom,
                    TransDate = x.TransDate,
                    WithSalary = x.WithSalary == true ? 1 : 0,
                    LetterTypeId = x.LetterTypeId,
                    RequestID = x.Id
                }).ToListAsync();

                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }
        public async Task<ResponseDTO> GetLetterType()
        {

            try
            {
                var requests = await _context.LetterType!
                .Select(x => new DropDownListDto
                {
                    Id = x.Id,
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
            var _result = await _context.SalaryCertificate!
                 .Where(x => x.Id == recID)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
            return ResponseDTO.Succeeded(_data: _result);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreateSalaryCertificate request)
        {

            try
            {
                var NewReq = new SalaryCertificateModel
                {
                    TransDate = request.TransDate,
                    LetterTypeId = request.LetterTypeId,
                    ToWhom = request.ToWhom,
                    WithSalary = request.WithSalary,
                    UserId = userId,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                    Integrated = false,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };


                await _context.AddAsync(NewReq);

                await _context.SaveChangesAsync();

                return ResponseDTO.Succeeded("Done", NewReq);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> SendToERP()
        {
            try
            {
                var requestList = await _context.SalaryCertificate!
                    .Where(x => x.Integrated == false).ToListAsync();

                foreach (var request in requestList)
                {
                    List<CreateLetterRequestDTO> DataList = new List<CreateLetterRequestDTO>();
                    CreateLetterRequestDTO newReq = new CreateLetterRequestDTO
                    {
                        //CompanyCodeID = "mena",
                        LetterTypeId = request.LetterTypeId,
                        RequestID = request.Id,
                        ToWhom = request.ToWhom,
                        TransDate = request.TransDate,
                        UserId = request.UserId,
                        WithSalary = request.WithSalary == true ? 1 : 0
                    };

                    DataList.Add(newReq);
                    var _erpResult = await RequestSrvs.CreateUserOrders(DataList);
                    if (_erpResult.IsPassed == true)
                    {
                        request.Integrated = true;
                        _context.Update(request);
                    }
                }

                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded("Done", requestList);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }
        public async Task DeleteRequest(int requestId)
        {
            var request = await _context.SalaryCertificate!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            _context.Remove(request);
            await _context.SaveChangesAsync();
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateSalaryCertificate reqModel)
        {
            var request = await _context.SalaryCertificate.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.TransDate = reqModel.TransDate;
            request.LetterTypeId = reqModel.LetterTypeId;
            request.ToWhom = reqModel.ToWhom;
            request.WithSalary = reqModel.WithSalary;
            //request.UserId = reqModel.UserId;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded("Done", request);

        }

    }
}

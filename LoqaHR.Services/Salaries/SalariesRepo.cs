using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Salaries;
using LoqaHR.Services.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Salaries
{
    public class SalariesRepo : ISalaries
    {
        private readonly AppDbContext _context;

        protected readonly IHttpContextAccessor httpContext;
        public SalariesRepo(AppDbContext context, IHttpContextAccessor _httpContext)
        {
            _context = context;
            httpContext = _httpContext;
        }

        public async Task<ResponseDTO> GetAll()
        {

            try
            {
                var requests = await _context.SalaryModel!
                .Select(x => new CreateSalaryDto
                {
                    SalaryCodeID = x.SalaryCodeID,
                    //YearID = x.YearID,
                    ActualDays = x.ActualDays,
                    DeservesSalary = x.DeservesSalary,
                    //MonthID = x.MonthID,
                    NetSalary = x.NetSalary,
                    Posted = x.Posted,
                    SalaryMonth = x.SalaryMonth,
                    SalaryYear = x.SalaryYear,
                    WorkerCodeID = x.WorkerCodeID
                }).ToListAsync();

                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }

        public async Task<ResponseDTO> GetSalaryReport()
        {
            try
            {
                var requests = await _context.SalaryReport!.Where(s => s.IsIntegrated == false).ToListAsync();

               var ERPData = requests.Select(x => new SalaryReportDto
                {
                    SalaryCodeID = x.SalaryCodeID,
                    WorkerCodeID = x.WorkerCodeID,
                    RequestID = x.Id

                }).ToList();
                foreach (var response in requests)
                {
                    response.IsIntegrated = true;
                }
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded("Done", ERPData);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }
        public async Task<ResponseDTO> GetSalaryList(int userId)
        {
            var users = await _context.Users.Where(c => c.Id == userId).FirstOrDefaultAsync();
            try
            {
                var requests = await _context.SalaryModel!.Include(i => i._company).Include(i => i.SalaryDetails)
                .Where(x => x.WorkerCodeID == users.UniqueId && x.Posted == true).OrderByDescending(o => o.RecID).ToListAsync();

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

        public async Task<ResponseDTO> PrintSalaryReport(SalaryReportDto request)
        {
            try
            {
                var userId = httpContext.HttpContext.GetUserId();
                SalaryReportModel NewReq = new SalaryReportModel
                {
                    SalaryCodeID = request.SalaryCodeID,
                    WorkerCodeID = request.WorkerCodeID,
                    CreatedAt = DateTime.Now,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                    UpdatedAt = DateTime.Now,
                };

                await _context.AddAsync(NewReq);

                await _context.SaveChangesAsync();

                return ResponseDTO.Succeeded("Done", NewReq);
            }
            catch (Exception ex)
            {
                return new ResponseDTO
                {
                    Message = ex.Message + " " + ex.StackTrace
                };
            }
        }
        public async Task<ResponseDTO> GetSalaryDetails(int userId, string SalaryCodeId)
        {
            var users = await _context.Users.Where(c => c.Id == userId).FirstOrDefaultAsync();
            try
            {
                var requests = await _context.SalaryModel!
                .Where(x => x.WorkerCodeID == users.UniqueId && x.SalaryCodeID == SalaryCodeId)
                .Include(x => x.SalaryDetails).FirstOrDefaultAsync();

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

        public async Task<ResponseDTO> GetByID(int recID)
        {
            var _result = await _context.SalaryModel!
                .Include(i => i.SalaryDetails)
                 .Where(x => x.Id == recID)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
            return ResponseDTO.Succeeded(_data: _result);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreateSalaryDto request)
        {

            try
            {
                var NewReq = new HR_SalaryModel
                {
                    SalaryCodeID = request.SalaryCodeID,
                    YearID = request.SalaryYear,
                    ActualDays = request.ActualDays,
                    DeservesSalary = request.DeservesSalary,
                    MonthID = request.SalaryMonth,
                    //NetSalary = request.NetSalary,
                    Posted = request.Posted,
                    SalaryMonth = request.SalaryMonth,
                    SalaryYear = request.SalaryYear,
                    WorkerCodeID = request.WorkerCodeID,
                    RecID = request.RecID,
                    DataAreaId = request.DataAreaId,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                if (request.SalaryDetails != null)
                {
                    var SalaryDetails = request.SalaryDetails?.Select(x => new HR_SalaryDetailsModel
                    {
                        Credit = x.Credit,
                        PayRollCodeID = x.PayRollCodeID,
                        DataAreaId = x.DataAreaId,
                        Debit = x.Debit,
                        PayRollCodes = x.PayRollCodes,
                        RecID = x.RecID,
                        SalaryCodeID = x.SalaryCodeID,
                        WorkerCodeID = x.WorkerCodeID

                    }).ToList();// as List<HR_SalaryDetailsModel>;
                    NewReq.SalaryDetails = SalaryDetails;
                }
                await _context.AddAsync(NewReq);

                await _context.SaveChangesAsync();

                return ResponseDTO.Succeeded("Done", NewReq);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace);
            }
        }
        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateSalaryDto reqModel)
        {
            var request = await _context.SalaryModel.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.SalaryCodeID = reqModel.SalaryCodeID;
            request.YearID = reqModel.SalaryYear;
            request.ActualDays = reqModel.ActualDays;
            request.DeservesSalary = reqModel.DeservesSalary;
            request.MonthID = reqModel.SalaryMonth;
            //request.NetSalary = reqModel.NetSalary;
            request.Posted = reqModel.Posted;
            request.SalaryMonth = reqModel.SalaryMonth;
            request.SalaryYear = reqModel.SalaryYear;
            request.WorkerCodeID = reqModel.WorkerCodeID;
            request.RecID = reqModel.RecID;
            request.DataAreaId = reqModel.DataAreaId;
            //request.UserId = reqModel.UserId;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            if (request.SalaryDetails != null)
            {
                var SalaryDetails = request.SalaryDetails as List<HR_SalaryDetailsModel>;
                request.SalaryDetails = SalaryDetails;
            }
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded("Done", request);

        }
        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            var request = await _context.TransferWorker!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            if (request.WorkflowState == RequestStatus.Pending)
            {
                _context.Remove(request);
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: request);
            }
            else
            {
                return ResponseDTO.Error("Record status not Pending!!");
            }
        }



    }
}

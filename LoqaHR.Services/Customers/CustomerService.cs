using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Customers;
using LoqaHR.Dtos;
using LoqaHR.Dtos.Client;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace LoqaHR.Services.Customers
{
    public class CustomerService : ICustomerService
    {
        private readonly AppDbContext _context;
        private readonly INotification _notification;

        public CustomerService(AppDbContext context,
            INotification notification)
        {
            _context = context;
            _notification = notification;
        }

        public async Task<ResponseDTO> GetReceipts()
        {
            try
            {
                var requests = await this.GetReceiptList();
                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace + " " + ex.InnerException?.Message);
            }
        }

        public async Task<ResponseDTO> GetReceiptsForWorker(int userId)
        {
            try
            {
                var requests = await this.GetReceiptList(userId: userId);
                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace + " " + ex.InnerException?.Message);
            }
        }

        public async Task<ResponseDTO> GetReceiptsByID(int Id)
        {
            try
            {
                var requests = await this.GetReceiptList(recid: Id);
                return ResponseDTO.Succeeded("Done", requests);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace + " " + ex.InnerException?.Message);
            }
        }
        public async Task<ResponseDTO> CreateReceipts(int userId, CreateCustomerReceipts request)
        {

            try
            {
                var CreatedRequest = new CustomerReceipts
                {
                    Amount = request.Amount,
                    ClientId = request.ClientId,
                    Description = request.Description,
                    IsPrePayment = request.IsPrePayment,
                    PaymMode = request.PaymMode,
                    TransDate = DateTime.ParseExact(request.TransDate, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                    CreatedBy = userId,
                    UpdatedBy = userId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                };


                await _context.AddAsync(CreatedRequest);

                await _context.SaveChangesAsync();

                await _notification.PostLeaveRequest(userId, NotiTypeEnum.Receipts);

                return ResponseDTO.Succeeded(_data: CreatedRequest);

            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace + " " + ex.InnerException?.Message);
            }
        }
        public async Task<ResponseDTO> UpdateReceipts(int userId, UpdateCustomerReceipts request)
        {
            try
            {
                var _Rec = await _context.CustomerReceipts.FindAsync(request.Id);
                if (request == null)
                {
                    return ResponseDTO.Error("Bad Request");
                }

                _Rec.Amount = request.Amount;
                _Rec.ClientId = request.ClientId;
                _Rec.Description = request.Description;
                _Rec.IsPrePayment = request.IsPrePayment;
                _Rec.PaymMode = request.PaymMode;
                _Rec.TransDate = DateTime.ParseExact(request.TransDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                _Rec.UpdatedBy = userId;
                _Rec.UpdatedAt = DateTime.Now;
                _context.Update(_Rec);
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: _Rec);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace + " " + ex.InnerException?.Message);
            }
        }

        public async Task<ResponseDTO> DeleteRequest(int requestId)
        {
            try
            {
                var request = await _context.HRMWorkerCertificate!
                    .FirstOrDefaultAsync(x => x.Id == requestId);
                _context.Remove(request);
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: request);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.Message + " " + ex.StackTrace + " " + ex.InnerException?.Message);
            }
        }

        private async Task<List<CustomerReceiptsDTO>> GetReceiptList(int? userId = null, int? recid = null)
        {
            var requests = await _context.CustomerReceipts
                .Where(x => (x.CreatedBy == userId || userId == null) && (x.Id == recid || recid == null))
                .Include(x => x.MethodOfPay)
                .Include(x => x.app_User)
                .Include(x => x.Client)
                .Include(x => x._company)
                .Select(request => new CustomerReceiptsDTO
                {
                    Id = request.Id,
                    CustomerName = request.Client.Name,
                    CustID = request.Client.CustID,
                    EmployeeName = request.app_User != null ? request.app_User.GetFullName() : "-",
                    PaymModeName = request.MethodOfPay.Description,
                    CompanyName = request._company != null ? request._company.Name : "-",
                    Amount = request.Amount,
                    ClientId = request.Client.Id,
                    Description = request.Description,
                    IsPrePayment = request.IsPrePayment,
                    CompanyLogo = request._company != null ? request._company.LogURL : "-",
                    PaymMode = request.PaymMode,
                    Posted = request.Posted,
                    TransDate = request.TransDate.ToString("dd/MM/yyyy"),
                }).ToListAsync();

            return requests;
        }

        public async Task<ResponseDTO> GetMethodOfPayment()
        {
            var rec = await _context.MethodOfPayment
                .Select(x => new DropDownListDto
                { Id = x.PaymMode, Name = x.Description })
                .ToListAsync();

            return ResponseDTO.Succeeded(_data: rec);
        }

    }
}

using LoqaHR.Access;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Assets;
using LoqaHR.Access.Tenant;
using LoqaHR.Dtos.AssetDtos;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.ViewModels.Employee;
using LoqaHR.Services.Branch;
using LoqaHR.Services.EmailSender;
using LoqaHR.Services.Helpers;
using LoqaHR.Services.Schedule;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text;

namespace LoqaHR.Services.Asset
{
    public class AssetService : IAssetService
    {
        private readonly AppDbContext _context;
        protected readonly IHttpContextAccessor httpContext;

        private readonly ILogger _loger;
        public AssetService(AppDbContext context,
            UserManager<AppUser> userManager,
            ITenant tenant, IAppEmailSender _emailSender,
            IScheduleManager ScdlSrvs, IBranchService branchService, ILogger loger)
        {
            _context = context;
            _loger = loger;
        }

        public async Task<ResponseDTO> GetAll(BaseFilterDto _serch = null)
        {
            var empData = _context.AssetModel.AsQueryable();

            string _serchTxt = _serch?.SearchProperty ?? "";

            if (!string.IsNullOrEmpty(_serchTxt))
                empData = empData.Where(e =>
                   e.AssetId != null && e.AssetId.Contains(_serchTxt)
                || e.AssetName != null && e.AssetName.Contains(_serchTxt)
                || e.BranchCode != null && e.BranchCode.Contains(_serchTxt)
                );

            empData = ApplySorting(empData, _serch);

            int totalRecoreds = await empData.CountAsync();

            int pageSize = _serch?.PageSize ?? 100;
            int pageIndex = _serch?.PageIndex ?? 1;
            empData = empData.Skip((pageIndex - 1) * pageSize).Take(pageSize);

            var ResultData = await empData.Select(emp => new AssetDto
            {
                id = emp.Id,
                AssetId = emp.AssetId,
                AssetName = emp.AssetName,
                BranchCode = emp.BranchCode,
                Location = emp.Location,
                Barcode = emp.Barcode,
                RoomNumber = emp.RoomNumber,
                Department = emp.Department,
                WorkerResponsible = emp.WorkerResponsible,
                SerialNum = emp.SerialNum,
                ModelYear = emp.ModelYear,
                Model = emp.Model,
                Make = emp.Make,
                WorkerName = emp.WorkerName,
                AssetType = emp.AssetType,
                AssetGroup = emp.AssetGroup,
                BranchSelfServicID = emp.BranchSelfServicID,
                DepartmentCode = emp.DepartmentCode,
                BusinessUnitCode = emp.BusinessUnitCode,
                AcquisitionDate = emp.AcquisitionDate,
                UserId = emp.UserId ?? 0,

            }).ToListAsync();


            var _result = ResponseDTO.SuccessPaginatedRes(data: ResultData, totalRecoreds, _serch.PageIndex, _serch.PageSize);

            return _result;
        }

        public async Task<ResponseDTO> GetById(string AssetId)
        {
            var recData = await _context.AssetModel.Where(x => x.AssetId == AssetId).FirstOrDefaultAsync();

            if (recData == null)
            {
                return ResponseDTO.Error("Can not found this record!!");
            }

            var _result = ResponseDTO.Succeeded(_data: recData);

            return _result;
        }


        private IQueryable<AssetModel> ApplySorting(IQueryable<AssetModel> query, BaseFilterDto serch)
        {
            if (string.IsNullOrEmpty(serch?.SortProperty))
                return query.OrderByDescending(m => m.Id);
            else
            {
                var isAscending = serch.IsAscending ?? true;

                switch (serch.SortProperty.Trim().ToLower())
                {
                    case "date":
                        return isAscending == true ? query.OrderBy(m => m.AcquisitionDate) : query.OrderByDescending(m => m.AcquisitionDate);

                    case "assetid":
                        return isAscending ? query.OrderBy(m => m.AssetId) : query.OrderByDescending(m => m.AssetId);

                    case "name":
                        return isAscending ? query.OrderBy(m => m.AssetName) : query.OrderByDescending(m => m.AssetName);

                    case "location":
                        return isAscending ? query.OrderBy(m => m.Location) : query.OrderByDescending(m => m.Location);
                    case "id":
                        return isAscending ? query.OrderBy(m => m.Id) : query.OrderByDescending(m => m.Id);
                    default:
                        return query.OrderByDescending(m => m.Id);
                }
            }

        }



        public async Task<ResponseDTO> CreateFromERP(AssetDto vm)
        {
            bool isNew = false;
            var checkRec = await _context.AssetModel.FirstOrDefaultAsync(x => x.AssetId == vm.AssetId);

            if (checkRec != null)
                isNew = false;
            else
            {
                isNew = true;
                checkRec = new AssetModel();
            }

            DateTime _todayDate = DateTime.Now;
            checkRec.AssetId = vm.AssetId;
            checkRec.AssetName = vm.AssetName;
            checkRec.BranchCode = vm.BranchCode;
            checkRec.Location = vm.Location;
            checkRec.Barcode = vm.Barcode;
            checkRec.RoomNumber = vm.RoomNumber;
            checkRec.BusinessUnitCode = vm.BusinessUnitCode;
            checkRec.Department = vm.Department;
            checkRec.WorkerResponsible = vm.WorkerResponsible;
            checkRec.SerialNum = vm.SerialNum;
            checkRec.ModelYear = vm.ModelYear;
            checkRec.Model = vm.Model;
            checkRec.Make = vm.Make;
            checkRec.WorkerName = vm.WorkerName;
            checkRec.AssetType = vm.AssetType;
            checkRec.AssetGroup = vm.AssetGroup;
            checkRec.DepartmentCode = vm.DepartmentCode;
            checkRec.BusinessUnitCode = vm.BusinessUnitCode;
            checkRec.AcquisitionDate = vm.AcquisitionDate;
            checkRec.UserId = vm.UserId == 0 ? null : vm.UserId;

            try
            {
                if (isNew == false)
                    _context.Update(checkRec);
                else
                    _context.Add(checkRec);
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data : checkRec);
            }
            catch (Exception ex)
            {
                _loger.Log(LogLevel.Error, ex.ToString());
                return ResponseDTO.Error($"Exception - {ex.Message}");
            }
        }
    }
}

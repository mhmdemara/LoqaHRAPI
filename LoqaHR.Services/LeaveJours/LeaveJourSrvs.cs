using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Leave;
using LoqaHR.Access.Models.LeaveJour;
using LoqaHR.Access.Tenant;
using LoqaHR.Dtos.LeaveJour;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Services.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;


namespace LoqaHR.Services.LeaveJours
{
    public class LeaveJourSrvs : ILeaveJourSrvs
    {
        private readonly AppDbContext _context;
        private readonly int? tenantId;
        protected readonly IHttpContextAccessor httpContext;

        public LeaveJourSrvs(AppDbContext context, ITenant tenantGetter, IHttpContextAccessor _httpContext)
        {
            tenantId = tenantGetter.SetDefualtTenant();
            _context = context;
            httpContext = _httpContext;
        }

        public async Task<ResponseDTO> GetAll(LeaveFilter _serch)
        {
            try
            {
                var _AllRecs = await _context.LeaveJour.ToListAsync();
                return ResponseDTO.Succeeded(_data: _AllRecs);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Exception {ex.Message}");
            }
        }

        public async Task<ResponseDTO> GetById(int ReqId)
        {
            var _AllRecs = await _context.LeaveJour.Include(i => i.JourLines).Where(r => r.Id == ReqId).FirstOrDefaultAsync();
            return ResponseDTO.Succeeded(_data: _AllRecs);
        }
        public async Task<ResponseDTO> CreateRec(CreateLeaveJourDto request)
        {
            LeaveJour _newJour = new LeaveJour();
            List<LeaveJourLines> JourLines = new List<LeaveJourLines>();

            try
            {
                //int _TenantId = 1;
                _newJour.TransDate = request.TransDate;
                _newJour.Description = request.Description;
                _newJour.Posted = false;
                var userId = httpContext.HttpContext.GetUserId();
                foreach (var JourLine in request.JourLines)
                {
                    LeaveJourLines _newLine = new LeaveJourLines();

                    _newLine.JourId = JourLine.JourId;
                    _newLine.Description = JourLine.Description;
                    _newLine.Days = JourLine.Days;
                    _newLine.IsOpeningBalance = JourLine.IsOpeningBalance;
                    _newLine.LeaveTypeId = JourLine.LeaveTypeId;
                    _newLine.UserId = JourLine.UserId;
                    _newJour.TransDate = request.TransDate;
                    _newLine.TenantId = tenantId.Value;
                    _newLine.CreatedAt = DateTime.UtcNow;
                    _newLine.UpdatedAt = DateTime.UtcNow;
                    _newLine.CreatedBy = userId;
                    _newLine.UpdatedBy = userId;
                    JourLines.Add(_newLine);
                }
                _newJour.JourLines = JourLines;
                _context.Add(_newJour);
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: _newJour);
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Exception {ex.Message}");
            }

        }

        public async Task<ResponseDTO> DeleteRec(int ReqId)
        {
            try
            {
                var _AllRecs = await _context.LeaveJour.Include(i => i.JourLines).Where(r => r.Id == ReqId && r.Posted == false).FirstOrDefaultAsync();
                if (_AllRecs != null && _AllRecs.Posted != false)
                {
                    _context.RemoveRange(_AllRecs.JourLines);
                    _context.Remove(_AllRecs);
                    await _context.SaveChangesAsync();

                    return ResponseDTO.Succeeded("Removed",_data: _AllRecs);
                }
                return ResponseDTO.Error($"Can not found unposted Record {ReqId}!!!");
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Exception {ex.Message}");
            }
        }



        public async Task<ResponseDTO> UpdateRec(int RecId, UpdateLeaveJourDto request)
        {
            throw new NotImplementedException();
        }

        public async Task<ResponseDTO> PostRec(int ReqId)
        {
            try
            {
                var _AllRecs = await _context.LeaveJour.Include(i => i.JourLines).Where(r => r.Id == ReqId && r.Posted == false).FirstOrDefaultAsync();
                if (_AllRecs != null && _AllRecs.Posted != false)
                {
                    List<LeaveTracker> trackerList = new List<LeaveTracker>();
                    foreach (var item in _AllRecs.JourLines)
                    {
                        LeaveTracker newtrack = new LeaveTracker
                        {
                            LeaveTypeId = item.LeaveTypeId,
                            Days = item.Days,
                            IsOpeningBalance = item.IsOpeningBalance,
                            TenantId = item.TenantId,
                            TransDate = _AllRecs.TransDate,
                            UserId = item.UserId,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow,
                            CreatedBy = item.CreatedBy,
                            UpdatedBy = item.UpdatedBy,
                        };
                        trackerList.Add(newtrack);
                    }
                    _AllRecs.Posted = true;
                    if (trackerList?.Count > 0)
                        _context.AddRange(trackerList);
                    await _context.SaveChangesAsync();

                    return ResponseDTO.Succeeded(_data: _AllRecs);
                }
                return ResponseDTO.Error($"Can not found unposted Record {ReqId}!!!");
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Exception {ex.Message}");
            }
        }
    }
}

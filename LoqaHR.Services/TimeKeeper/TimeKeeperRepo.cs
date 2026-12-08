using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.TimeKeeper;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.TimeKeeper
{
    public class TimeKeeperRepo : ITimeKeeper
    {
        private readonly AppDbContext _context;

        public TimeKeeperRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ResponseDTO> GetAll()
        {

            try
            {
                var requests = await _context.TimeKeeper!.Include(s=>s.Schedule).Include(u=>u.AppUser)
                .Select(x => new SalaryCertificateDTO
                {
                    Id = x.Id,
                    ScheduleName = x.Schedule.Description,
                    UserName = x.AppUser.EmplyeeName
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
            var _result = await _context.TimeKeeper!
                 .Where(x => x.Id == recID)
                 .OrderByDescending(x => x.CreatedAt)
                 .Select(x => x.Id)
                 .FirstOrDefaultAsync();
            return ResponseDTO.Succeeded(_data: _result);
        }

        public async Task<ResponseDTO> CreateNew(int userId, CreateTimeKeeper request)
        {

            try
            {
                var NewReq = new TimeKeeperModel
                {
                    ScheduleID = request.ScheduleID,
                   UserId = request.UserId,
                    CreatedBy = userId,
                    UpdatedBy = userId,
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

        public async Task DeleteRequest(int requestId)
        {
            var request = await _context.TimeKeeper!
                .FirstOrDefaultAsync(x => x.Id == requestId);
            _context.Remove(request);
            await _context.SaveChangesAsync();
        }

        public async Task<ResponseDTO> UpdateRequest(int userId, UpdateTimeKeeper reqModel)
        {
            var request = await _context.TimeKeeper.FindAsync(reqModel.Id);
            if (request == null)
            {
                return new ResponseDTO
                {
                    IsSuccess = false,
                };
            }

            request.ScheduleID = reqModel.ScheduleID;
            request.UserId = reqModel.UserId;
            request.UpdatedAt = DateTime.Now;
            request.UpdatedBy = userId;
            _context.Update(request);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded("Done", request);

        }

    }
}

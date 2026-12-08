using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Announcement;
using LoqaHR.Dtos.Branch;
using LoqaHR.Services.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Data;


namespace LoqaHR.Services.Announcement
{
    public class AnnouncementService : IAnnouncementService
    {
        private readonly AppDbContext _context;
        protected readonly IHttpContextAccessor httpContext;
        private readonly IPushNotification _pushNotification;
        public AnnouncementService(AppDbContext context, IPushNotification notification, IHttpContextAccessor _httpContext)
        {
            _context = context;
            httpContext = _httpContext;
            _pushNotification = notification;
        }
        public async Task<ResponseDTO> GetAll()
        {
            var _result = await _context.AnnouncementTbl.Select(c=> new AnnouncementDTO
            {
                Title = c.Title,
                Description = c.Description,
                HasDetails = c.HasDetails,
                PictureURL = c.PictureURL,

            }).ToListAsync();

            return ResponseDTO.Succeeded(_data: _result);
        }

        public async Task<ResponseDTO> CreateRec(CreateAnnouncement RecModel)
        {
            var userid = httpContext.HttpContext.GetUserId();
            AnnouncementModel NewRec = new AnnouncementModel();
            NewRec.Title = RecModel.Title;
            NewRec.Description = RecModel.Description;
            NewRec.PictureURL = RecModel.PictureURL;
            NewRec.HasDetails = RecModel.HasDetails;
            NewRec.IsActive = RecModel.IsActive;
            NewRec.HasPublished = RecModel.HasPublished;
            NewRec.SendEmail = RecModel.SendEmail;
            NewRec.CreatedAt = DateTime.UtcNow;
            NewRec.UpdatedAt = DateTime.UtcNow;
            NewRec.CreatedBy = userid;
            NewRec.UpdatedBy = userid;
            _context.AnnouncementTbl.Add(NewRec);

            await _context.SaveChangesAsync();

            await _pushNotification.SendPushToAll(RecModel.Description, RecModel.Title, NotiTypeEnum.Announcement, NewRec.SendEmail ?? false);
            return ResponseDTO.Succeeded(_data: NewRec);
        }
        public async Task<ResponseDTO> UpdateRec(int id, UpdateAnnouncement RecModel)
        {
            var userid = httpContext.HttpContext.GetUserId();
            var NewRec = await _context.AnnouncementTbl.FindAsync(id);
            if (NewRec == null)
                return ResponseDTO.Error("Can not find the record");

            // Update fields
            NewRec.Title = RecModel.Title;
            NewRec.Description = RecModel.Description;
            NewRec.PictureURL = RecModel.PictureURL;
            NewRec.HasDetails = RecModel.HasDetails;
            NewRec.IsActive = RecModel.IsActive;
            NewRec.HasPublished = RecModel.HasPublished;
            NewRec.UpdatedAt = DateTime.UtcNow;
            NewRec.UpdatedBy = userid;// branch.UpdatedBy;

            await _context.SaveChangesAsync();


            return ResponseDTO.Succeeded(_data: NewRec);
        }
        public async Task<ResponseDTO> DeleteRec(int id)
        {
            var branch = await _context.AnnouncementTbl.FindAsync(id);
            if (branch == null)
                return ResponseDTO.Error("Can not find the record");

            _context.AnnouncementTbl.Remove(branch);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: branch);
        }

        

    }
}

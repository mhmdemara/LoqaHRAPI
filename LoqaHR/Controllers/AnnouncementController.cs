using LoqaHR.Dtos.Announcement;
using LoqaHR.Services.Announcement;
using LoqaHR.Services.ReviewBalances;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    public class AnnouncementController : BaseController
    {
        private readonly IAnnouncementService _review;

        public AnnouncementController(IAnnouncementService review)
        {
            _review = review;
        }
        [HttpGet(APIRoutes.Announcement.ActiveAnnouncement)]
        public async Task<IActionResult> GetAnnouncement()
        {
            var _result = await _review.GetAll();
            return Ok(_result);
        }

        [HttpPost(APIRoutes.Announcement.CreateNew)]
        public async Task<IActionResult> CreateNew([FromBody] CreateAnnouncement newRec)
        {
            var _result = await _review.CreateRec(newRec);
            return Ok(_result);
        }
    }
}

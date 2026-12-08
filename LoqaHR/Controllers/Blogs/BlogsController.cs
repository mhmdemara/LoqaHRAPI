using LoqaHR.Dtos.Blog;
using LoqaHR.Services.Blogs;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers.Blogs
{
   
    [ApiController]
    public class BlogsController : ControllerBase
    {
        private readonly IBlogService _context;

        public BlogsController(IBlogService context)
        {
            _context = context;
        }

        // GET: api/ReservationInformations
        [HttpGet(APIRoutes.Blogs.GetAll)]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult> GetAll()
        {
            var _Rec = await _context.GetAllRecsAsync();
            return Ok(_Rec);
        }

        [HttpGet(APIRoutes.Blogs.GetAllActive)]
        public async Task<ActionResult> GetActiveAll()
        {
            var _Rec = await _context.GetAllRecsAsync(true);
            return Ok(_Rec);
        }

        // GET: api/ReservationInformations/5
        [HttpGet(APIRoutes.Blogs.GetByID + "/{id}")]
        public async Task<ActionResult> GetByID(string id)
        {
            var _Rec = await _context.GetOneInfoAsync(id);
            return Ok(_Rec);
        }

        [HttpPost(APIRoutes.Blogs.CreateNew)]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> CreateNew(CreatePageDTO RecModel)
        {
            var _Rec = await _context.CreateRecAsync(RecModel);
            return Ok(_Rec);
        }

        [HttpPut(APIRoutes.Blogs.UpdateRec + "/{id}")]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult> UpdateRec(Guid id, UpdateBlogDTO RecModel)
        {
            var _Rec = await _context.UpdateRecAsync(id, RecModel);
            return Ok(_Rec);
        }


        [HttpGet(APIRoutes.Blogs.DeleteRec + "/{id}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> DeleteRec(Guid id)
        {
            var _Rec = await _context.DeleteRec(id);
            return Ok(_Rec);
        }
    }
}

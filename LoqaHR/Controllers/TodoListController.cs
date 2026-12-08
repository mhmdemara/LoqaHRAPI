using LoqaHR.Dtos.Todo;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Todo;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [ApiController]
    [Authorize]
    public class TodoListController : BaseController
    {
        private readonly ITodo _interFace;

        public TodoListController(ITodo interFace)
        {
            _interFace = interFace;
        }

        [HttpGet(APIRoutes.Todo.GetRequests)]
        public async Task<IActionResult> GetRequests()
        {
            var result = await _interFace.GetRequests(HttpContext.GetUserId());
            return Ok(result);
        }

        [HttpPost(APIRoutes.Todo.CreateRequest)]
        public async Task<IActionResult> CreateRequest([FromBody] CreateTodoRequest request)
        {
            var result = await _interFace.CreateRequest(HttpContext.GetUserId(),request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Todo.UpdateRequest)]
        public async Task<IActionResult> UpdateRequest([FromBody] UpdateTodoRequest request)
        {
            var result = await _interFace.UpdateRequest(HttpContext.GetUserId(),request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Todo.UpdateStatus)]
        public async Task<IActionResult> UpdateStatus(int id)
        {
            var result = await _interFace.UpdateStatus(HttpContext.GetUserId(), id);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Todo.DeleteRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _interFace.DeleteRequest(id);
            return Ok(result);
        }
    }
}

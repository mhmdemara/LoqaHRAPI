using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Organization;
using LoqaHR.Services.Organization;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Departments of the company (was a fixed sample list).
    /// getAll keeps the old shape (id, name, code, description, isActive) for the mobile app's transfer form.
    /// </summary>
    [Authorize]
    [ApiController]
    public class DepartmentController : BaseController
    {
        private readonly IOrganizationService _org;

        public DepartmentController(IOrganizationService org)
        {
            _org = org;
        }

        [HttpGet(APIRoutes.Department.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _org.GetDepartments();
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet(APIRoutes.Department.GetById)]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _org.GetDepartments();
            var row = (result.Data as IEnumerable<DepartmentDto>)?.FirstOrDefault(d => d.Id == id);
            return row == null ? BadRequest(ResponseDTO.Error("Department not found")) : Ok(ResponseDTO.Succeeded("Done", row));
        }

        [HttpPost(APIRoutes.Department.Create)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Create([FromBody] CreateDepartment request)
        {
            var result = await _org.CreateDepartment(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.Department.Update)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Update([FromBody] UpdateDepartment request)
        {
            var result = await _org.UpdateDepartment(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.Department.Delete)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Delete([FromBody] int id)
        {
            var result = await _org.DeleteDepartment(id);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}

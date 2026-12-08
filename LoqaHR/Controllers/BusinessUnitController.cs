using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Organization;
using LoqaHR.Services.Organization;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Business units of the company (was a fixed sample list).
    /// getAll keeps the old shape (id, name, code, description, isActive) for the mobile app's transfer form.
    /// </summary>
    [Authorize]
    [ApiController]
    public class BusinessUnitController : BaseController
    {
        private readonly IOrganizationService _org;

        public BusinessUnitController(IOrganizationService org)
        {
            _org = org;
        }

        [HttpGet(APIRoutes.BusinessUnit.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _org.GetBusinessUnits();
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet(APIRoutes.BusinessUnit.GetById)]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _org.GetBusinessUnits();
            var row = (result.Data as IEnumerable<BusinessUnitDto>)?.FirstOrDefault(d => d.Id == id);
            return row == null ? BadRequest(ResponseDTO.Error("Business unit not found")) : Ok(ResponseDTO.Succeeded("Done", row));
        }

        [HttpPost(APIRoutes.BusinessUnit.Create)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Create([FromBody] CreateBusinessUnit request)
        {
            var result = await _org.CreateBusinessUnit(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.BusinessUnit.Update)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Update([FromBody] UpdateBusinessUnit request)
        {
            var result = await _org.UpdateBusinessUnit(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.BusinessUnit.Delete)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Delete([FromBody] int id)
        {
            var result = await _org.DeleteBusinessUnit(id);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}

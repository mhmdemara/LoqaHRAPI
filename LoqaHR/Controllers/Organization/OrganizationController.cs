using LoqaHR.Services.Organization;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class OrganizationController : BaseController
    {
        private readonly IOrganizationService _org;

        public OrganizationController(IOrganizationService org)
        {
            _org = org;
        }

        /// <summary>Active employees with their manager id: the web draws the tree.</summary>
        [HttpGet(APIRoutes.OrganizationRoute.Chart)]
        public async Task<IActionResult> Chart()
        {
            var result = await _org.GetOrgChart();
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}

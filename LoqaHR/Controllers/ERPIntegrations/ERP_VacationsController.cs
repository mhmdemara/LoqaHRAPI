
using LoqaHR.ERPBasicCofig.Interfaces;
using LoqaHR.ERPIntegration.Interfaces;
using LoqaHR.ERPIntegration.Model;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace LoqaHRAPI.Controllers.ERPIntegrations
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class ERP_VacationsController : BaseController
    {
        private readonly IERPClient api_Client;

        public ERP_VacationsController(IERPClient Srvc)
        {
            api_Client = Srvc;
        }
        [HttpGet("GetWorkers")]
        public async Task<IActionResult> GetWorkers()
        {
            var _prod = new
            {
                _companyId = "DEMF"
            };
            var PostedLiens = JsonSerializer.Serialize(_prod);
            var PostResult = await api_Client.PostOperation(ERPURLModel.GetWorkers.ToString(), PostedLiens);
            
            return Ok(PostResult);
        }

        

    }
}

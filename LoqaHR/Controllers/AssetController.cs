using LoqaHR.Dtos.AssetDtos;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.ViewModels.Employee;
using LoqaHR.Services.Asset;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
   // [Authorize]
    [ApiController]
    public class AssetController : BaseController
    {
        private readonly IAssetService _Srvs;
        public AssetController(IAssetService context)
        {
            _Srvs = context;
        }

        [HttpGet(APIRoutes.AssetRoute.GetAll)]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilterDto vm)
        {

            var result = await _Srvs.GetAll(vm);
            return Ok(result);
        }

        [HttpGet(APIRoutes.AssetRoute.GetRequestById)]
        public async Task<IActionResult> GetRequestById(string Id)
        {

            var result = await _Srvs.GetById(Id);
            return Ok(result);
        }


        [HttpPost(APIRoutes.AssetRoute.CreateFromERP)]
        public async Task<IActionResult> CreateFromERP([FromBody] AssetDto vm)
        {
            var result = await _Srvs.CreateFromERP(vm);
            return Ok(result);
        }
    }
}

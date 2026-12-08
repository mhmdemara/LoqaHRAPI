using DocumentFormat.OpenXml.Office2010.ExcelAc;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Branch;
using LoqaHR.Services.Branch;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Org.BouncyCastle.Asn1.Ocsp;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class BusinessUnitController : BaseController
    {
        private readonly IBranchService _branchService;

        public BusinessUnitController(IBranchService branchService)
        {
            _branchService = branchService;
        }

        // GET: api/Branch
        [HttpGet(APIRoutes.BusinessUnit.GetAll)]
        public async Task<IActionResult> GetBranches()
        {
            List<BusinessUnitRecord> businessUnits = new()
{
    new BusinessUnitRecord(1, "HQ", "HQ", "HQ"),
    new BusinessUnitRecord(2, "HHC", "HHC", "HHC team"),
    new BusinessUnitRecord(3, "Clinic", "Clinic", "Clinic development")
};
            var _result = ResponseDTO.Succeeded(_data: businessUnits);
            return Ok(_result);
        }

        public record BusinessUnitRecord(
    int Id,
    string Name,
    string Code,
    string Description = "",
    bool IsActive = true,
    DateTime? CreatedDate = null
);

        // GET: api/Branch/5
        [HttpGet(APIRoutes.BusinessUnit.GetById)]
        public async Task<IActionResult> GetBranch(int id)
        {
            var _result = await _branchService.GetBranchByIdAsync(id);
            return Ok(_result);
        }

        // POST: api/Branch
        [HttpPost(APIRoutes.BusinessUnit.Create)]
        public async Task<IActionResult> PostBranch(CreateBranch branch)
        {
            var _result = await _branchService.CreateBranchAsync(branch);
            return Ok(_result);
        }

        // PUT: api/Branch/5
        [HttpPut(APIRoutes.BusinessUnit.Update)]
        public async Task<IActionResult> PutBranch(int id, UpdateBranch branch)
        {
            var updateRes = await _branchService.UpdateBranchAsync(id, branch);
            return Ok(updateRes);
        }

        // DELETE: api/Branch/5
        [HttpDelete(APIRoutes.BusinessUnit.Delete)]
        public async Task<IActionResult> DeleteBranch(int id)
        {
            var deleteRes = await _branchService.DeleteBranchAsync(id);
            return Ok(deleteRes);
        }
    }
}

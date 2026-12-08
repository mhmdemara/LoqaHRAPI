using LoqaHR.Dtos.Branch;
using LoqaHR.Services.Branch;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static LoqaHRAPI.Routes.APIRoutes;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class BranchController : BaseController
    {
        private readonly IBranchService _branchService;

        public BranchController(IBranchService branchService)
        {
            _branchService = branchService;
        }

        // GET: api/Branch
        [HttpGet(APIRoutes.Branch.GetAll)]
        public async Task<IActionResult> GetBranches()
        {
            var _result = await _branchService.GetBranchesAsync();
            return Ok(_result);
        }
        [HttpGet(APIRoutes.Branch.GetAllDDl)]
        public async Task<IActionResult> GetBranchesDDl()
        {
            var _result = await _branchService.GetBranchesDDl();
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Branch.GetBranchUsers)]
        public async Task<IActionResult> GetBranchUsers(int BranchId)
        {
            var _result = await _branchService.GetBranchUsers(BranchId);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Branch.GetUserBranches)]
        public async Task<IActionResult> GetUserBranches(int UserId)
        {
            var _result = await _branchService.GetUserBranches(UserId);
            return Ok(_result);
        }

        // GET: api/Branch/5
        [HttpGet(APIRoutes.Branch.GetById)]
        public async Task<IActionResult> GetBranch(int id)
        {
            var _result = await _branchService.GetBranchByIdAsync(id);
            return Ok(_result);
        }

        // POST: api/Branch
        [HttpPost(APIRoutes.Branch.Create)]
        [Authorize(Roles ="admin,hr")]
        public async Task<IActionResult> PostBranch(CreateBranch branch)
        {
            var _result = await _branchService.CreateBranchAsync(branch);
            return Ok(_result);
        }

        [HttpPost(APIRoutes.Branch.UpdateUserBranch)]
        public async Task<IActionResult> UpdateUserBranch(UpdateUserBranch branch)
        {
            var _result = await _branchService.UpdateUserBranch(branch);
            return Ok(_result);
        }

        [HttpPost(APIRoutes.Branch.UpdateBranchUsers)]
        [Authorize(Roles ="admin,hr")]
        public async Task<IActionResult> UpdateBranchUsers(UpdateBranchUsers branch)
        {
            var _result = await _branchService.UpdateBranchUsers(branch);
            return Ok(_result);
        }

        // PUT: api/Branch/5
        [HttpPost(APIRoutes.Branch.Update)]
        [Authorize(Roles ="admin,hr")]
        public async Task<IActionResult> PutBranch(int id,[FromBody] UpdateBranch branch)
        {
            var updateRes = await _branchService.UpdateBranchAsync(id, branch);
            return Ok(updateRes);
        }

        // DELETE: api/Branch/5
        [HttpDelete(APIRoutes.Branch.Delete)]
        [Authorize(Roles ="admin,hr")]
        public async Task<IActionResult> DeleteBranch(int id)
        {
            var deleteRes = await _branchService.DeleteBranchAsync(id);
            return Ok(deleteRes);
        }
    }
}

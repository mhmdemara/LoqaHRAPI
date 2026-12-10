using LoqaHR.Access;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Dtos.Employee;
using LoqaHR.Services.Employee;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Employee documents (with expiry) and employment contracts. HR manages them; an employee reads his own
    /// (my*) and can download his own files.
    /// </summary>
    [Authorize]
    [ApiController]
    public class EmployeeRecordsController : BaseController
    {
        private readonly IEmployeeRecordsService _service;

        public EmployeeRecordsController(IEmployeeRecordsService service)
        {
            _service = service;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

        private IActionResult Result(LoqaHR.Access.Dtos.ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        // ---------------------------------------------------------- documents
        /// <summary>?userId&amp;typeId&amp;state=NoExpiry|Valid|ExpiringSoon|Expired&amp;search</summary>
        [HttpGet(APIRoutes.EmployeeRecordsRoute.Documents)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Documents([FromQuery] int? userId, [FromQuery] int? typeId, [FromQuery] DocumentState? state, [FromQuery] string? search) =>
            Result(await _service.GetDocuments(userId, typeId, state, search));

        [HttpGet(APIRoutes.EmployeeRecordsRoute.MyDocuments)]
        public async Task<IActionResult> MyDocuments() => Result(await _service.GetMyDocuments(HttpContext.GetUserId()));

        [HttpGet(APIRoutes.EmployeeRecordsRoute.MissingDocuments)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> MissingDocuments() => Result(await _service.GetMissingDocuments());

        [HttpGet(APIRoutes.EmployeeRecordsRoute.DocumentsSummary)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> DocumentsSummary() => Result(await _service.GetDocumentsSummary());

        [HttpPost(APIRoutes.EmployeeRecordsRoute.SaveDocument)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> SaveDocument([FromBody] SaveEmployeeDocument request) =>
            Result(await _service.SaveDocument(request, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.EmployeeRecordsRoute.DeleteDocument)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> DeleteDocument([FromBody] int id) => Result(await _service.DeleteDocument(id));

        [HttpPost(APIRoutes.EmployeeRecordsRoute.UploadDocumentFile)]
        [Authorize(Roles = "admin,hr")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UploadDocumentFile([FromForm] int id, IFormFile file)
        {
            if (file == null) return Result(LoqaHR.Access.Dtos.ResponseDTO.Error("Select a file"));
            await using var s = file.OpenReadStream();
            return Result(await _service.UploadFile(RecruitmentEntity.EmployeeDocument, id, s, file.FileName, file.Length, HttpContext.GetUserId()));
        }

        // ---------------------------------------------------------- contracts
        /// <summary>?userId&amp;status=Active|Renewed|Ended&amp;endingWithinDays&amp;search</summary>
        [HttpGet(APIRoutes.EmployeeRecordsRoute.Contracts)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Contracts([FromQuery] int? userId, [FromQuery] ContractStatus? status, [FromQuery] int? endingWithinDays, [FromQuery] string? search) =>
            Result(await _service.GetContracts(userId, status, endingWithinDays, search));

        [HttpGet(APIRoutes.EmployeeRecordsRoute.MyContracts)]
        public async Task<IActionResult> MyContracts() => Result(await _service.GetMyContracts(HttpContext.GetUserId()));

        [HttpPost(APIRoutes.EmployeeRecordsRoute.SaveContract)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> SaveContract([FromBody] SaveEmployeeContract request) =>
            Result(await _service.SaveContract(request, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.EmployeeRecordsRoute.RenewContract)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> RenewContract([FromBody] RenewEmployeeContract request) =>
            Result(await _service.RenewContract(request, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.EmployeeRecordsRoute.EndContract)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> EndContract([FromBody] EndEmployeeContract request) =>
            Result(await _service.EndContract(request, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.EmployeeRecordsRoute.DeleteContract)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> DeleteContract([FromBody] int id) => Result(await _service.DeleteContract(id));

        [HttpPost(APIRoutes.EmployeeRecordsRoute.UploadContractFile)]
        [Authorize(Roles = "admin,hr")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UploadContractFile([FromForm] int id, IFormFile file)
        {
            if (file == null) return Result(LoqaHR.Access.Dtos.ResponseDTO.Error("Select a file"));
            await using var s = file.OpenReadStream();
            return Result(await _service.UploadFile(RecruitmentEntity.EmployeeContract, id, s, file.FileName, file.Length, HttpContext.GetUserId()));
        }

        /// <summary>Excel template for importing contracts: one row per contract, one column per active salary code.</summary>
        [HttpGet(APIRoutes.EmployeeRecordsRoute.ContractsTemplate)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> ContractsTemplate([FromServices] IContractImport import) =>
            File(await import.TemplateAsync(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "contracts-import.xlsx");

        /// <summary>
        /// Contracts from the Excel template. apply = false: check every row, nothing saved. apply = true: save all
        /// rows, or none when a row has errors. data = { total, valid, created, applied, rows: [{ row, errors }] }.
        /// </summary>
        [HttpPost(APIRoutes.EmployeeRecordsRoute.ImportContracts)]
        [Authorize(Roles = "admin,hr")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> ImportContracts([FromServices] IContractImport import, IFormFile file, [FromForm] bool apply = false)
        {
            if (file == null || file.Length == 0) return Result(LoqaHR.Access.Dtos.ResponseDTO.Error("Select the Excel file"));
            if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)) return Result(LoqaHR.Access.Dtos.ResponseDTO.Error("Use the Excel template (.xlsx)"));
            await using var s = file.OpenReadStream();
            using var ms = new MemoryStream();
            await s.CopyToAsync(ms);
            ms.Position = 0;
            // always 200: the rows with their errors are the answer
            return Ok(await import.ImportAsync(ms, apply, HttpContext.GetUserId()));
        }

        // ---------------------------------------------------------- files
        [HttpGet(APIRoutes.EmployeeRecordsRoute.DownloadFile)]
        public async Task<IActionResult> DownloadFile(int fileId)
        {
            var f = await _service.Download(fileId, HttpContext.GetUserId(), IsHr);
            if (f == null) return NotFound();
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(f.Value.Content, f.Value.File.ContentType, f.Value.File.FileName);
        }
    }

    /// <summary>Probation periods and their evaluations (manager: direct reports, HR: everyone; employee: own dates).</summary>
    [Authorize]
    [ApiController]
    public class ProbationController : BaseController
    {
        private readonly IProbationService _service;

        public ProbationController(IProbationService service)
        {
            _service = service;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

        private IActionResult Result(LoqaHR.Access.Dtos.ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        /// <summary>?status=InProgress|UnderReview|Confirmed|Terminated&amp;endingWithinDays</summary>
        [HttpGet(APIRoutes.ProbationRoute.List)]
        public async Task<IActionResult> List([FromQuery] ProbationStatus? status, [FromQuery] int? endingWithinDays) =>
            Result(await _service.GetList(HttpContext.GetUserId(), IsHr, status, endingWithinDays));

        [HttpGet(APIRoutes.ProbationRoute.GetById)]
        public async Task<IActionResult> GetById([FromQuery] int id) => Result(await _service.GetById(id, HttpContext.GetUserId(), IsHr));

        [HttpGet(APIRoutes.ProbationRoute.Mine)]
        public async Task<IActionResult> Mine() => Result(await _service.GetMine(HttpContext.GetUserId()));

        [HttpPost(APIRoutes.ProbationRoute.Start)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Start([FromBody] StartProbation request) => Result(await _service.Start(request, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.ProbationRoute.Evaluate)]
        public async Task<IActionResult> Evaluate([FromBody] EvaluateProbation request) =>
            Result(await _service.Evaluate(request, HttpContext.GetUserId(), IsHr));

        [HttpPost(APIRoutes.ProbationRoute.CancelEvaluation)]
        public async Task<IActionResult> CancelEvaluation([FromBody] int evaluationId) =>
            Result(await _service.CancelEvaluation(evaluationId, HttpContext.GetUserId(), IsHr));

        [HttpPost(APIRoutes.ProbationRoute.Delete)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Delete([FromBody] int id) => Result(await _service.Delete(id));
    }
}

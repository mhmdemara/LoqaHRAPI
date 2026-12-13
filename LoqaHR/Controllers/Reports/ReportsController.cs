using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Reports;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Reports;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Phase 3 reports (HR): headcount, turnover, Saudization (Nitaqat) with the workforce data it needs,
    /// payroll structure, learning / talent indicators, the report builder with saved reports and
    /// Excel / CSV export, and the keys of the Power BI feed.
    /// </summary>
    [Authorize(Roles = "admin,hr,superadmin")]
    [ApiController]
    public class ReportsController : BaseController
    {
        private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        private readonly IReportService _reports;
        private readonly IReportBuilderService _builder;

        public ReportsController(IReportService reports, IReportBuilderService builder)
        {
            _reports = reports;
            _builder = builder;
        }

        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        // ---------------------------------------------------------- standard reports
        [HttpGet(APIRoutes.ReportsRoute.Headcount)]
        public async Task<IActionResult> Headcount([FromQuery] string? date) => Result(await _reports.Headcount(date));

        [HttpGet(APIRoutes.ReportsRoute.Turnover)]
        public async Task<IActionResult> Turnover([FromQuery] string? from, [FromQuery] string? to, [FromQuery] string? department) =>
            Result(await _reports.Turnover(from, to, department));

        [HttpGet(APIRoutes.ReportsRoute.Nitaqat)]
        public async Task<IActionResult> Nitaqat([FromQuery] string? date) => Result(await _reports.Nitaqat(date));

        [HttpGet(APIRoutes.ReportsRoute.Payroll)]
        public async Task<IActionResult> Payroll([FromQuery] string? department) => Result(await _reports.Payroll(department));

        [HttpGet(APIRoutes.ReportsRoute.LearningTalent)]
        public async Task<IActionResult> LearningTalent([FromQuery] int? year) => Result(await _reports.LearningTalent(year));

        // ---------------------------------------------------------- workforce data (nationality, disability)
        [HttpGet(APIRoutes.ReportsRoute.Workforce)]
        public async Task<IActionResult> Workforce([FromQuery] string? search, [FromQuery] bool missingOnly = false) =>
            Result(await _reports.Workforce(search, missingOnly));

        [HttpPost(APIRoutes.ReportsRoute.SaveWorkforce)]
        public async Task<IActionResult> SaveWorkforce([FromBody] SaveWorkforceDto dto) => Result(await _reports.SaveWorkforce(dto, HttpContext.GetUserId()));

        [HttpGet(APIRoutes.ReportsRoute.WorkforceTemplate)]
        public async Task<IActionResult> WorkforceTemplate() => File(await _reports.WorkforceTemplateAsync(), Xlsx, "workforce-import.xlsx");

        [HttpPost(APIRoutes.ReportsRoute.ImportWorkforce)]
        [RequestSizeLimit(10_000_000)]
        public async Task<IActionResult> ImportWorkforce(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest(ResponseDTO.Error("Choose a file"));
            await using var stream = file.OpenReadStream();
            return Result(await _reports.ImportWorkforce(stream, HttpContext.GetUserId()));
        }

        // ---------------------------------------------------------- report builder
        [HttpGet(APIRoutes.ReportsRoute.Datasets)]
        public IActionResult Datasets() => Result(_builder.Datasets());

        [HttpPost(APIRoutes.ReportsRoute.Preview)]
        public async Task<IActionResult> Preview([FromBody] ReportConfigDto config) => Result(await _builder.Preview(config));

        [HttpGet(APIRoutes.ReportsRoute.Saved)]
        public async Task<IActionResult> Saved() => Result(await _builder.Saved(HttpContext.GetUserId()));

        [HttpGet(APIRoutes.ReportsRoute.Get)]
        public async Task<IActionResult> Get([FromQuery] int id) => Result(await _builder.Get(id, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.ReportsRoute.Save)]
        public async Task<IActionResult> Save([FromBody] SaveReportDto dto) => Result(await _builder.Save(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.ReportsRoute.Delete)]
        public async Task<IActionResult> Delete([FromBody] int id) => Result(await _builder.Delete(id, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.ReportsRoute.Run)]
        public async Task<IActionResult> Run([FromBody] int id) => Result(await _builder.Run(id, HttpContext.GetUserId()));

        [HttpGet(APIRoutes.ReportsRoute.Export)]
        public async Task<IActionResult> Export([FromQuery] int id, [FromQuery] string format = "xlsx") =>
            ExportResult(await _builder.Export(id, null, format, HttpContext.GetUserId()), format);

        [HttpPost(APIRoutes.ReportsRoute.ExportConfig)]
        public async Task<IActionResult> ExportConfig([FromBody] ReportConfigDto config, [FromQuery] string format = "xlsx") =>
            ExportResult(await _builder.Export(null, config, format, HttpContext.GetUserId()), format);

        private IActionResult ExportResult((byte[]? File, string Name, string? Error) r, string format) =>
            r.File == null ? BadRequest(ResponseDTO.Error(r.Error ?? "Export failed")) : File(r.File, format == "csv" ? "text/csv" : Xlsx, r.Name);

        // ---------------------------------------------------------- Power BI keys
        [HttpGet(APIRoutes.ReportsRoute.BiKeys)]
        public async Task<IActionResult> BiKeys() => Result(await _builder.Keys());

        [HttpPost(APIRoutes.ReportsRoute.CreateBiKey)]
        public async Task<IActionResult> CreateBiKey([FromBody] CreateBiKeyDto dto) => Result(await _builder.CreateKey(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.ReportsRoute.RevokeBiKey)]
        public async Task<IActionResult> RevokeBiKey([FromBody] int id) => Result(await _builder.RevokeKey(id, HttpContext.GetUserId()));
    }

    /// <summary>
    /// Power BI data feed. In Power BI: Get data → Web → Advanced, URL
    /// https://&lt;api&gt;/api/v1/bi/data/employees and the header X-Api-Key = the company key.
    /// </summary>
    [AllowAnonymous]
    [ApiController]
    public class BiFeedController : ControllerBase
    {
        private readonly IBiFeedService _feed;

        public BiFeedController(IBiFeedService feed) => _feed = feed;

        private string? Key => Request.Headers["X-Api-Key"].FirstOrDefault();

        private IActionResult Result(BiFeedResult r) => r.Status switch
        {
            BiFeedStatus.Ok => Ok(r.Data),
            BiFeedStatus.Unauthorized => Unauthorized(),
            BiFeedStatus.Forbidden => StatusCode(403, new { error = r.Error }),
            BiFeedStatus.NotFound => NotFound(new { error = r.Error }),
            _ => BadRequest(new { error = r.Error }),
        };

        [HttpGet(APIRoutes.BiRoute.Datasets)]
        public async Task<IActionResult> Datasets() => Result(await _feed.DatasetsAsync(Key));

        [HttpGet(APIRoutes.BiRoute.Dataset)]
        public async Task<IActionResult> Dataset(string dataset, [FromQuery] string? from, [FromQuery] string? to) =>
            Result(await _feed.DatasetAsync(Key, dataset, from, to));

        [HttpGet(APIRoutes.BiRoute.Report)]
        public async Task<IActionResult> Report(int id) => Result(await _feed.ReportAsync(Key, id));
    }
}

using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Services.ImportData;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class ImportDataController : BaseController
    {
        #region Controller Setup
        private readonly IImportService ExcelServic;
        // GET: Cust
        public ImportDataController( IImportService _ExcelServic) 
        {
            ExcelServic = _ExcelServic;
        }
        #endregion

        [HttpPost(APIRoutes.Import.ImportData)]
        public async Task<ActionResult> UploadExcelFiles(IFormFile formFile, ImportType uploadType)
        {
            var message = await ExcelServic.UploadAnyObject(formFile, uploadType);
            return Ok(message);
        }
    }
}

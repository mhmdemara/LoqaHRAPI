using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Dtos.ViewModels.Employee;
using LoqaHR.Services.EmailSender;
using LoqaHR.Services.Employee;
//using LinqToExcel;
using Microsoft.AspNetCore.Http;
using System.Data;
using System.Data.OleDb;

namespace LoqaHR.Services.ImportData
{
    public class ImportService : IImportService
    {
        private readonly AppDbContext _context;
        protected readonly IHttpContextAccessor httpContext;
        protected readonly IEmployeeService EmpSrvs;
        private readonly IAppEmailSender emailSender;
        public ImportService(AppDbContext context,
            IEmployeeService _EmpSrvs, IAppEmailSender _emailSender)
        {
            _context = context;
            emailSender = _emailSender;
            EmpSrvs = _EmpSrvs;

        }

        public async Task<ResponseDTO> UploadAnyObject(IFormFile FileUpload, ImportType uploadType)
        {

            string MsgResult = "";
            if (FileUpload != null)
            {
                // tdata.ExecuteCommand("truncate table OtherCompanyAssets");  
                if (FileUpload.ContentType == "application/vnd.ms-excel" || FileUpload.ContentType == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
                {
                    string pathToExcelFile = this.UploadFilePath(FileUpload);
                    //var excelFile = this.GetExcelQueryFactory(pathToExcelFile);
                    string sheetName = "Sheet1";
                    switch (uploadType)
                    {
                        case ImportType.Workers:
                        case ImportType.UserDataEmail:
                            return null; //await this.UploadWorkers(excelFile, sheetName, uploadType);
                            break;
                        default:

                            break;

                    }

                    //deleting excel file from folder  
                    if ((System.IO.File.Exists(pathToExcelFile)))
                    {
                        System.IO.File.Delete(pathToExcelFile);
                    }
                }
                else
                {
                    MsgResult += "Only Excel file format is allowed";
                }
            }
            else
            {
                MsgResult += "Please choose Excel file";
            }
            return ResponseDTO.Error(MsgResult);
        }

        /*private async Task<ResponseDTO> UploadWorkers(ExcelQueryFactory excelFile, string sheetName, ImportType imprtTyp = ImportType.Workers)
        {
            string MsgResult = "";
            int SuccessCount = 0;
            List<AppUser> dataList = new List<AppUser>();
            try
            {
                var excelTbl = from a in excelFile.Worksheet<CreateUpdateEmployee>(sheetName) select a;

                var userid = _context.GetUserID();
                foreach (var usrData in excelTbl)
                {

                    switch (imprtTyp)
                    {
                        case ImportType.Workers:
                            var result = await EmpSrvs.CreateRequest(userid, usrData);
                            if (result != null && result.IsSuccess)
                            {
                                SuccessCount++;
                                if (result.Data != null)
                                    dataList.Add(result.Data as AppUser);
                            }
                            else
                            {
                                MsgResult += result.Message;
                                var _userEmailOld = await EmpSrvs.SendEmail(usrData);
                                if (_userEmailOld != null && _userEmailOld.IsSuccess)
                                {
                                    //_resultList.Add(usrData);
                                    SuccessCount++;
                                }
                            }
                            break;
                        case ImportType.UserDataEmail:
                            List<object> _resultList = new List<object>();
                            var _userEmail = await EmpSrvs.SendEmail(usrData);
                            if (_userEmail != null && _userEmail.IsSuccess)
                            {
                                _resultList.Add(usrData);
                                SuccessCount++;
                            }
                            break;
                    }
                }
            }

            catch (Exception ex)
            {
                return ResponseDTO.Error(ex.ToString());
            }

            if (SuccessCount > 0)
            {
                MsgResult += "Done";
                //await _context.AddRangeAsync(dataList);
                //await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded(MsgResult, dataList);
            }
            else
            {
                MsgResult += "No Records";
            }
            return ResponseDTO.Error(MsgResult);
        }*/
        private string UploadFilePath(IFormFile FileUpload)
        {
            var filename = Path.Combine("wwwroot/Upload/Profile/", FileUpload.FileName); // "Images");
            var targetpath = Path.Combine(Directory.GetCurrentDirectory(), filename);
            using (var stream = new FileStream(targetpath, FileMode.Create))
            {
                FileUpload.CopyTo(stream);
            }
            return targetpath;
        }
       /* private ExcelQueryFactory GetExcelQueryFactory(string pathToExcelFile)
        {
            var connectionString = "";
            if (pathToExcelFile.EndsWith(".xls"))
            {
                connectionString = string.Format("Provider=Microsoft.Jet.OLEDB.4.0; data source={0}; Extended Properties=Excel 8.0;", pathToExcelFile);
            }
            else if (pathToExcelFile.EndsWith(".xlsx"))
            {

                connectionString = string.Format("Provider=Microsoft.ACE.OLEDB.16.0;Data Source={0};Extended Properties=\"Excel 12.0 Xml;HDR=YES;IMEX=1\";", pathToExcelFile);
            }

            var adapter = new OleDbDataAdapter("SELECT * FROM [Sheet1$]", connectionString);
            var ds = new DataSet();

            adapter.Fill(ds, "ExcelTable");

            DataTable dtable = ds.Tables["ExcelTable"];
            var excelFile = new ExcelQueryFactory(pathToExcelFile);
            return excelFile;
        }*/

    }
}

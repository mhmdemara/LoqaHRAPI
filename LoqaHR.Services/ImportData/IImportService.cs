using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Services.ImportData
{
    public interface IImportService
    {
        Task<ResponseDTO> UploadAnyObject(IFormFile FileUpload, ImportType uploadType);
    }
}

using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.AssetDtos;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.ViewModels.Employee;
using LoqaHR.Dtos.WorkerRelatives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Services.Asset
{
    public interface IAssetService
    {
        Task<ResponseDTO> GetAll(BaseFilterDto _serch= null);

        Task<ResponseDTO> GetById(string AssetId);
        Task<ResponseDTO> CreateFromERP(AssetDto _recData);
    }
}

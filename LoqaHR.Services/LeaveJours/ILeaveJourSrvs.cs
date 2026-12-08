using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.ExitVisa;
using LoqaHR.Dtos.LeaveJour;
using LoqaHR.Dtos.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Services.LeaveJours
{
    public interface ILeaveJourSrvs
    {
        Task<ResponseDTO> GetAll(LeaveFilter _serch);

        Task<ResponseDTO> GetById(int ReqId);
        Task<ResponseDTO> CreateRec(CreateLeaveJourDto request);

        Task<ResponseDTO> UpdateRec(int RecId, UpdateLeaveJourDto request);

        Task<ResponseDTO> PostRec(int requestId);
        Task<ResponseDTO> DeleteRec(int requestId);


    }
}

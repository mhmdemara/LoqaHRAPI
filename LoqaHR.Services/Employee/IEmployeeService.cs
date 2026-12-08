using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.ViewModels.Employee;
using LoqaHR.Dtos.WorkerRelatives;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Services.Employee
{
    public interface IEmployeeService
    {
        Task<ResponseDTO> GetAllEmp(BaseFilterDto _serch= null);

        Task<ResponseDTO> GetDropDownList(string? _search ="");
        Task<ResponseDTO> GetEmployeeTeam(int UserId,BaseFilterDto _serch = null);
        Task<ResponseDTO> CreateRequest(int userId, CreateUpdateEmployee vm);

        Task<ResponseDTO> UpdateUserRoles(UpdateUserRoles branch);

        Task<ResponseDTO> SendDataByEmail();
        Task<ResponseDTO> UpdateUserFromERP(UpdateEmployeeData _userData);
        Task<ResponseDTO> GetUserRoles(int UserID);
        Task<ResponseDTO> SendEmail(CreateUpdateEmployee vm);
    }
}

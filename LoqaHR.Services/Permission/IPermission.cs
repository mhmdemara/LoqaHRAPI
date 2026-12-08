using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Permission;

namespace LoqaHR.Services.Permission
{
    public interface IPermission
    {
        Task<ResponseDTO> GetPermissionTypes();

        Task<ResponseDTO> GetPermissionRequests(int userId);
        Task<ResponseDTO> GetRequestById(int ReqId, int userId = 0);
        Task<ResponseDTO> CreatePermissionRequest(CreatePermissionRequest request);


        Task<ResponseDTO> UpdatePermissionRequest(UpdatePermissionRequest request);
        

        Task<int?> GetLastRequestId(int userId);

        Task DeleteRequest(int requestId);

    }
}

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Permission;

namespace LoqaHR.Services.MobileAppSetup
{
    public interface IMobileAppSetup
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> GetByID(int id);
        Task<ResponseDTO> CreateNew(int userId, CreatePermissionType request);


        Task<ResponseDTO> UpdateRequest(int userId, UpdatePermissionType request);
        

        Task DeleteRequest(int requestId);

    }
}

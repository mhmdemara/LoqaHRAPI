using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Permission;
using LoqaHR.Dtos.TimeKeeper;

namespace LoqaHR.Services.TimeKeeper
{
    public interface ITimeKeeper
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> GetByID(int id);
        Task<ResponseDTO> CreateNew(int userId, CreateTimeKeeper request);


        Task<ResponseDTO> UpdateRequest(int userId, UpdateTimeKeeper request);
        

        Task DeleteRequest(int requestId);

    }
}

using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Client;

namespace LoqaHR.Services.Client
{
    public interface IClient
    {
        Task<ResponseDTO> GetAll();

        Task<ResponseDTO> Create(CreateUpdateRequest request, int userId);

        Task<ResponseDTO> Update(CreateUpdateRequest request, int clientId, int userId);

        Task<ResponseDTO> Delete(int clientId);
    }
}


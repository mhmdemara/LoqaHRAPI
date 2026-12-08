using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Visit;
using Microsoft.AspNetCore.Http;

namespace LoqaHR.Services.Visit
{
    public interface IVisit
    {
        Task<ResponseDTO> Create(int userId, CreateVisitRequest request, IFormFile file);


    }
}

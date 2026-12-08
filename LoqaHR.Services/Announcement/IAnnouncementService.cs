using LoqaHR.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Branch;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Announcement;
namespace LoqaHR.Services.Announcement
{
    public interface IAnnouncementService
    {
        Task<ResponseDTO> GetAll();
        Task<ResponseDTO> CreateRec(CreateAnnouncement branch);

        Task<ResponseDTO> UpdateRec(int id, UpdateAnnouncement branch);
        Task<ResponseDTO> DeleteRec(int id);
    }
}

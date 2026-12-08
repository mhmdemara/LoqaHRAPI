using LoqaHR.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Branch;
using LoqaHR.Access.Dtos;
namespace LoqaHR.Services.Branch
{
    public interface IBranchService
    {
        Task<ResponseDTO> GetBranchesAsync();
        Task<ResponseDTO> GetBranchesDDl();

        Task<ResponseDTO> GetUserBranches(int UserId);
        Task<ResponseDTO> GetBranchUsers(int BranchId);
        Task<ResponseDTO> GetBranchByIdAsync(int id);
        Task<ResponseDTO> CreateBranchAsync(CreateBranch branch);

        Task<ResponseDTO> UpdateUserBranch(UpdateUserBranch branch);

        Task<ResponseDTO> UpdateBranchUsers(UpdateBranchUsers branch);
        Task<ResponseDTO> UpdateBranchAsync(int id, UpdateBranch branch);
        Task<ResponseDTO> DeleteBranchAsync(int id);
    }
}

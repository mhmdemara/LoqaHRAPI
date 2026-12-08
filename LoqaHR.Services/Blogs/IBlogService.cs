
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Blog;

namespace LoqaHR.Services.Blogs
{
    public interface IBlogService
    {
        Task<ResponseDTO> GetBlogsAsync(bool isPublished = false);
        Task<ResponseDTO> GetAllRecsAsync(bool isPublished = false);

        Task<ResponseDTO> GetOneInfoAsync(string slug);

        Task<ResponseDTO> CreateRecAsync(CreatePageDTO companyInfoDto);

        Task<ResponseDTO> UpdateRecAsync(Guid ID, UpdateBlogDTO companyInfoDt);

        Task<ResponseDTO> DeleteRec(Guid id);
    }
}

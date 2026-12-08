using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Blogs;
using LoqaHR.Dtos.Blog;
using LoqaHR.Services.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Blogs
{
    public class BlogService : IBlogService
    {
        private readonly AppDbContext dbcontext;
        private readonly IHttpContextAccessor _httpContext;

        public BlogService(AppDbContext _dbcontext, IHttpContextAccessor httpContextAccessor)
        {
            dbcontext = _dbcontext;
            _httpContext = httpContextAccessor;
        }

        public async Task<ResponseDTO> GetBlogsAsync(bool isPublished = false)
        {
            var projects = await dbcontext.BlogPage.Where(b => b.IsPublished == true || isPublished == false)
                            .ToListAsync();

            var Recs = projects.Select(r => new BaseBlogDTO
            {
                Id = r.Id,
                Title = r.Title,
                Slug = r.Slug,
                ImageURL = r.ImageURL,
                MetaDescription = r.MetaDescription
            }).ToList();

            return ResponseDTO.Succeeded( _data: Recs);
        }
        public async Task<ResponseDTO> GetAllRecsAsync(bool isPublished = false)
        {
            var projects = await dbcontext.BlogPage.Where(b => b.IsPublished == true || isPublished == false)
                            .ToListAsync();

            var Recs = projects.Select(r => new BlogDTO
            {
                Id = r.Id,
                Title = r.Title,
                Slug = r.Slug,
                Content = r.Content, // Accept HTML
                MetaTitle = r.MetaTitle,
                MetaDescription = r.MetaDescription,
            }).ToList();

            return ResponseDTO.Succeeded(_data: Recs);
        }

        public async Task<ResponseDTO> GetOneInfoAsync(string slug)
        {
            // Use a single query with all includes to avoid multiple round trips
            var project = await dbcontext.BlogPage
                .AsSplitQuery()  // Avoid cartesian explosion for multiple collections
                .FirstOrDefaultAsync(m => m.Slug == slug);

            if (project == null)
                return ResponseDTO.Error("Can not found the Record!!!");
            return ResponseDTO.Succeeded(_data: project);
        }

        public async Task<ResponseDTO> CreateRecAsync(CreatePageDTO dto)
        {
            try
            {
              var userID =  _httpContext.HttpContext.GetUserId();
                var page = new BlogPage
                {
                    Title = dto.Title,
                    Slug = dto.Slug.ToLower().Trim(),
                    Content = dto.Content, // HTML stored directly
                    MetaTitle = dto.MetaTitle,
                    MetaDescription = dto.MetaDescription,
                    ImageURL = dto.ImageURL,
                    IsPublished = false,
                    CreatedAt = DateTime.UtcNow,
                    UserId = userID

                };
                dbcontext.Add(page);
                await dbcontext.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: page);
            }
            catch (Exception ex)
            {
                string expStr = $"Error {ex.Message} - {ex.InnerException?.Message}";
                return ResponseDTO.ErrorData( expStr , dto);
            }
        }
        public async Task<ResponseDTO> UpdateRecAsync(Guid id, UpdateBlogDTO dto)
        {
            try
            {
                var page = await dbcontext.BlogPage.FindAsync(id);
                if (page == null)
                    return ResponseDTO.Error("Can not found the Record!!!");

                page.Title = dto.Title;
                page.Slug = dto.Slug;
                page.Content = dto.Content;
                page.MetaTitle = dto.MetaTitle;
                page.MetaDescription = dto.MetaDescription;
                page.UpdatedAt = DateTime.UtcNow;

                dbcontext.Update(page);
                await dbcontext.SaveChangesAsync();
                return ResponseDTO.Succeeded(_data: page);
            }
            catch (Exception ex)
            {
                string expStr = $"Error {ex.Message} - {ex.InnerException?.Message}";
                return ResponseDTO.ErrorData(expStr, dto);
            }
        }
        public async Task<ResponseDTO> DeleteRec(Guid id)
        {
            try
            {
                var rec = await dbcontext.BlogPage.FindAsync(id);
                if (rec == null)
                {
                    return ResponseDTO.Error("NotFound");
                }

                dbcontext.BlogPage.Remove(rec);
                await dbcontext.SaveChangesAsync();

                return ResponseDTO.Succeeded(_data:rec);
            }
            catch (Exception ex)
            {
                string expStr = $"Error {ex.Message} - {ex.InnerException?.Message}";
                return ResponseDTO.Error(expStr);
            }
        }

    }
}

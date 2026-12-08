using System;
using System.Collections.Generic;
using System.Text;

namespace LoqaHR.Dtos.Blog
{
    public class BlogDTO : UpdateBlogDTO
    {
    }
    public class CreatePageDTO
    {
        public string Title { get; set; }
        public string Slug { get; set; }
        public string Content { get; set; }  // Accept HTML
        public string? MetaTitle { get; set; }
        public string? MetaDescription { get; set; }
        public string? ImageURL { get; set; }
    }
    public class UpdateBlogDTO : CreatePageDTO
    {
        public Guid? Id { get; set; }
    }
   

    public class BaseBlogDTO
    {
        public string Title { get; set; }
        public string Slug { get; set; }
        public Guid? Id { get; set; }
        public string? MetaDescription { get; set; }
        public string? ImageURL { get; set; }
    }
}

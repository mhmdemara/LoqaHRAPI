using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace LoqaHR.Access.Models.Blogs
{
    public class BlogPage
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [MaxLength(200)]
        public string Title { get; set; }

        [Required]
        [MaxLength(200)]
        public string Slug { get; set; }

        [Required]
        public string Content { get; set; }  // HTML Stored Here

        [MaxLength(200)]
        public string? ImageURL { get; set; }
        [MaxLength(200)]
        public string? MetaTitle { get; set; }

        [MaxLength(200)]
        public string? MetaDescription { get; set; }

        public bool IsPublished { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public int? UserId { get; set; }
    }
}

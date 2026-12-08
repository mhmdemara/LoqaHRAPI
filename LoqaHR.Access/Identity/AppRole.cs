using Microsoft.AspNetCore.Identity;

namespace LoqaHR.Access.Identity
{
    public class AppRole : IdentityRole<int>
    {
        //[Column(TypeName = "NVARCHAR(MAX)")]
        public string? Access { get; set; }

    }
}

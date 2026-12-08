using LoqaHR.Access.Identity;
using LoqaHR.Access.Tenant;
using LoqaHR.Access.Tenant.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.Base
{
    public class BaseModel: BaseModelWithOutID
    {
        [Key]
        [Display(Name = "Sl.No")]
        public int Id { get; set; } 
    }

    public class BaseModelWithOutID : BaseTenant
    {

        [Display(Name = "Created On")]
        public DateTime CreatedAt { get; set; }
        [Display(Name = "Updated On")]
        public DateTime UpdatedAt { get; set; }

        public int? CreatedBy { get; set; }

        public int? UpdatedBy { get; set; }


        [ForeignKey("CreatedBy")]
        [NotMapped]
        public virtual AppUser? app_User { get; set; }
    }

    public class BaseCreatedDateID
    {
        [Display(Name = "Created On")]
        public DateTime CreatedAt { get; set; }
        [Display(Name = "Updated On")]
        public DateTime UpdatedAt { get; set; }

        public int? CreatedBy { get; set; }

        public int? UpdatedBy { get; set; }


        [ForeignKey("CreatedBy")]
        [NotMapped]
        public virtual AppUser? app_User { get; set; }
    }
    public class BaseTenant
    {
        [StringLength(10)]
        public string Tenant { get; set; } = Tenants.Internet;

        public int TenantId { get; set; }

        [ForeignKey("TenantId")]
        public virtual TenantModel? _company { get; set; }
    }

    public class BaseNoTenantModel : BaseCreatedDateID
    {
        [Key]
        [Display(Name = "Sl.No")]
        public int Id { get; set; }
    }
}

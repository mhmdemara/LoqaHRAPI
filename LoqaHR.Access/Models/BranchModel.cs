using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models;

public class BranchModel : BaseModel
{
    [StringLength(120)]
    public string Name { get; set; }

    [StringLength(20)]
    public string ShortName { get; set; }

    [StringLength(30)]
    public string? ERPCode { get; set; } = "";

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public double? AllowedMeters { get; set; } = 250;

    public ICollection<UserBranchsModel> UserBranches { get; set; }
    // public ICollection<AppUser> Users { get; set; }
}

public class UserBranchsModel : BaseModel
{
   /* [Key]
    [Display(Name = "Sl.No")]
    public int Id { get; set; }*/
    public int UserId { get; set; }

    public int BranchId { get; set; }

    public bool? IsPrimary { get; set; } = false;

    [ForeignKey("UserId")]
    public virtual AppUser? User { get; set; }
    [ForeignKey("BranchId")]
    public virtual BranchModel? Branch { get; set; }

    public string ShortName
    {
        get
        {
            if (Branch != null)
                return Branch.ShortName;
            return "";
        }
    }

    public string FirstName
    {
        get
        {
            if (User != null)
                return User.FirstName;
            return "";
        }
    }
}

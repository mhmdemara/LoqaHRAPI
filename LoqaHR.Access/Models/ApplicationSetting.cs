using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models;

public class ApplicationSetting:BaseModel
{
    [StringLength(100)]
    public string Key { get; set; }
    [StringLength(200)]
    public string? Value { get; set; }
}

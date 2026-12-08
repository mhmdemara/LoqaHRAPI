using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models
{
    public class UserDeviceModel : BaseModel
    {
        [StringLength(120)]
        public string? DeviceType { get; set; }
        [StringLength(500)]
        public string? DeviceId { get; set; }
        [StringLength(500)]
        public string? Brand { get; set; }
        [StringLength(500)]
        public string? Board { get; set; }

        [MaxLength(100)]
        public string? SdkVersion { get; set; }
        [StringLength(500)]
        public string? Model { get; set; }
        [StringLength(3000)]
        public string? Token { get; set; } = string.Empty;

        public int? BatteryPercentage { get; set; } = 0;

        public bool? IsOnline { get; set; } = false;

        public bool? IsGPSOn { get; set; } = false;

        public bool? IsWifiOn { get; set; } = false;

        [MaxLength(5)]
        public int? SignalStrength { get; set; } = 0;

        [Column(TypeName = "decimal(10, 7)")]
        public decimal? Latitude { get; set; }

        [Column(TypeName = "decimal(10, 7)")]
        public decimal? Longitude { get; set; }

        [MaxLength(1000)]
        public string? Address { get; set; }

        public bool IsMock { get; set; } = false;

        [ForeignKey(nameof(User))]
        public int UserId { get; set; }

        public AppUser User { get; set; }
    }
}

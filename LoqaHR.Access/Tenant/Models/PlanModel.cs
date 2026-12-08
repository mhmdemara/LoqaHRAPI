using LoqaHR.Access.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Tenant.Models
{
    public class PlanModel
    {
        public int Id { get; set; }

        [MaxLength(50)]
        public string Name { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        public decimal Price { get; set; }

        public int MaxEmployeesAllowed { get; set; }

        public int MaxClients { get; set; }

        public int MaxAdminAccount { get; set; }

        public int MaxTeamsAllowed { get; set; }

        public int MaxPersonAllowedPerTeam { get; set; }

        public PlanType Type { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public PlanStatus Status { get; set; } = PlanStatus.Active;

        public bool IsPromotional { get; set; } = false;

        public List<TenantSubscriptionModel>? TenantSubscriptions { get; set; }

        public List<OrderModel>? Orders { get; set; }
    }

    public enum PlanStatus
    {
        Active,
        InActive
    }

    public enum PlanType
    {
        Weekly,
        Monthly,
        Yearly
    }
}

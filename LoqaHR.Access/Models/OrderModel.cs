using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Tenant.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models
{
    public class OrderModel : NoTenantBaseModel
    {
        [MaxLength(20)]
        public string OrderId { get; set; }

        [MaxLength(300)]
        public string? Description { get; set; }

        public int TenantId { get; set; }

        [ForeignKey(nameof(Plan))]
        public int PlanId { get; set; }
        public PlanModel? Plan { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        public decimal Amount { get; set; }
        [StringLength(120)]
        public string? PaymentResponse { get; set; }

        public OrderStatus Status { get; set; } = OrderStatus.Created;

        public TenantSubscriptionModel? TenantSubscription { get; set; }
    }

    public enum OrderStatus
    {
        Created,
        Pending,
        Success,
        Failed,
        FailedWException
    }
}

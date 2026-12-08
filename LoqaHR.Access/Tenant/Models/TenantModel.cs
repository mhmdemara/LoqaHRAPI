using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Tenant.Models
{
    public class TenantModel : NoTenantBaseModel
    {

        [MaxLength(20)]
        public string Name { get; set; }

        [MaxLength(20)]
        public string NormalizedName { get; set; }

        [MaxLength(150)]
        public string? Description { get; set; }


        [MaxLength(100)]
        public string? LogURL { get; set; }

        

        public List<AppUser>? Users { get; set; }

        [ForeignKey(nameof(Plan))]
        public int? PlanId { get; set; }

        public PlanModel? Plan { get; set; }

        public SubscriptionStatusEnum SubscriptionStatus { get; set; } = SubscriptionStatusEnum.OnBoarding;

        public List<TenantSubscriptionModel>? Subscriptions { get; set; }
    }

    public enum SubscriptionStatusEnum
    {
        Active,
        Expired,
        OnBoarding,
        PlanChoose,
        PaymentPending,
        PaymentFailed,
        PaymentSuccess,
        Banned
    }
}

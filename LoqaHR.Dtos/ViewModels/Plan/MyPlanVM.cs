using LoqaHR.Access.Tenant.Models;

namespace LoqaHR.Dtos.ViewModels.Plan
{
    public class MyPlanVM
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public string? Description { get; set; }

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

        public DateTime ExpireDate { get; set; }

        public SubscriptionStatusEnum SubscriptionStatus { get; set; }
    }
}

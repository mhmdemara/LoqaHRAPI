using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Tenant
{
    /// <summary>One row of the public pricing table (GET api/v1/public/tenant/plans).</summary>
    public class PublicPlanDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        /// <summary>"Weekly" | "Monthly" | "Yearly" (sent as text so the landing page can merge rows by name)</summary>
        public string Type { get; set; }
        public int MaxEmployeesAllowed { get; set; }
        public int MaxAdminAccount { get; set; }
        public int MaxTeamsAllowed { get; set; }
        public bool IsPromotional { get; set; }
        public string Status { get; set; }
    }

    /// <summary>Body of POST api/v1/public/tenant/register (sent by the LoqaHR landing page).</summary>
    public class RegisterTenantDto
    {
        [Required, MaxLength(120)]
        public string CompanyName { get; set; }

        /// <summary>lowercase latin code, saved as Tenants.NormalizedName (used by /careers/{code})</summary>
        [Required, MinLength(3), MaxLength(40), RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$")]
        public string CompanyCode { get; set; }

        public string EmployeesRange { get; set; }

        /// <summary>id of the chosen plan row (null when the landing page shows its built-in fallback plans)</summary>
        public int? PlanId { get; set; }

        /// <summary>fallback plan key (starter / growth) when PlanId is null</summary>
        public string? PlanKey { get; set; }

        /// <summary>"Monthly" | "Yearly"</summary>
        public string BillingCycle { get; set; }

        [Required, MaxLength(60)]
        public string FirstName { get; set; }

        [Required, MaxLength(60)]
        public string LastName { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        [Required, MaxLength(20)]
        public string PhoneNumber { get; set; }

        [Required, MinLength(8)]
        public string Password { get; set; }

        /// <summary>"ar" | "en" (UI language of the new admin)</summary>
        public string Language { get; set; }
    }

    public class RegisterTenantResultDto
    {
        public int TenantId { get; set; }
        public string CompanyCode { get; set; }
        /// <summary>value the admin types in the login "Employee ID" field</summary>
        public string Username { get; set; }
        public DateTime TrialEndsAt { get; set; }
    }


    public class TenantDefualtDto
    {
        public int TenantId { get; set; }

        public int UserId { get; set; }
    }
}

using DocumentFormat.OpenXml.InkML;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Access.Tenant;
using LoqaHR.Access.Tenant.Models;
using LoqaHR.Dtos.Tenant;
using LoqaHR.Services.Tenant;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using static LoqaHRAPI.Routes.APIRoutes;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Anonymous endpoints used by the LoqaHR landing page (pricing table + company signup).
    ///
    /// GET  api/v1/public/tenant/plans              active plans (Plans table)
    /// GET  api/v1/public/tenant/checkCode?code=x   is the company code free?
    /// POST api/v1/public/tenant/register           Tenant + trial Order + TenantSubscription + first admin user
    ///
    /// Built against the existing models in LoqaHR.Access (PlanModel, TenantModel, OrderModel,
    /// TenantSubscriptionModel, AppUser). See backend/README_AR.md for the integration checklist.
    /// </summary>
    [ApiController]
    [AllowAnonymous]
    [Route("api/v1/public/tenant")]
    public class PublicTenantController : ControllerBase
    {
        private const int TrialDays = 14;
        private const string AdminRole = "admin";

        private static readonly Regex CodeRegex = new("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.Compiled);

        /// <summary>codes that would clash with app routes or look official</summary>
        private static readonly HashSet<string> ReservedCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            "admin", "api", "app", "www", "careers", "dashboard", "login", "authentication",
            "support", "help", "loqa", "loqahr", "public", "static", "assets",
        };

        private readonly AppDbContext _db;
        private readonly UserManager<AppUser> _userManager;
        private readonly ITenant _tenant;
        private readonly ITenantService _tenantSrvs;

        private readonly ILogger<PublicTenantController> _logger;

        public PublicTenantController(
            AppDbContext db,
            UserManager<AppUser> userManager,
            ITenant tenant,
            ITenantService tenantSrvs,
            ILogger<PublicTenantController> logger)
        {
            _db = db;
            _userManager = userManager;
            _tenant = tenant;
            _logger = logger;
            _tenantSrvs = tenantSrvs;
        }

        // ------------------------------------------------------------------ plans
        [HttpGet("plans")]
        public async Task<IActionResult> Plans()
        {
            var plans = await _db.Plans.AsNoTracking()
                .Where(p => p.Status == PlanStatus.Active && p.Type != PlanType.Weekly)
                .OrderBy(p => p.Price)
                .Select(p => new PublicPlanDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    Type = p.Type.ToString(),
                    MaxEmployeesAllowed = p.MaxEmployeesAllowed,
                    MaxAdminAccount = p.MaxAdminAccount,
                    MaxTeamsAllowed = p.MaxTeamsAllowed,
                    IsPromotional = p.IsPromotional,
                    Status = p.Status.ToString(),
                })
                .ToListAsync();

            return Ok(new { isSuccess = true, message = "", data = plans });
        }

        // ------------------------------------------------------------- check code
        [HttpGet("checkCode")]
        public async Task<IActionResult> CheckCode([FromQuery] string code)
        {
            code = (code ?? "").Trim().ToLowerInvariant();
            var valid = CodeRegex.IsMatch(code) && code.Length is >= 3 and <= 40 && !ReservedCodes.Contains(code);
            var taken = valid && await _db.Tenants.AsNoTracking().AnyAsync(t => t.NormalizedName == code);
            return Ok(new { isSuccess = true, message = "", data = new { available = valid && !taken } });
        }

        // --------------------------------------------------------------- register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterTenantDto dto)
        {
            if (!ModelState.IsValid)
                return Fail("landing.signup.errors.generic");

            var code = dto.CompanyCode.Trim().ToLowerInvariant();
            var email = dto.Email.Trim();
            if (!CodeRegex.IsMatch(code) || ReservedCodes.Contains(code))
                return Fail("landing.signup.errors.code");
            if (await _db.Tenants.AnyAsync(t => t.NormalizedName == code))
                return Fail("landing.signup.errors.codeTaken");
            if (await _userManager.FindByNameAsync(email) != null || await _userManager.FindByEmailAsync(email) != null)
                return Fail("landing.signup.errors.emailTaken");

            var plan = await ResolvePlanAsync(dto);
            if (plan == null)
                return Fail("landing.signup.errors.noPlan");

            var now = DateTime.UtcNow;
            var trialEnd = now.AddDays(TrialDays);

            var strategy = _db.Database.CreateExecutionStrategy();
            try
            {
                var outcome = await strategy.ExecuteAsync(async () =>
                {
                    // a retry starts clean: drop entities tracked by the failed attempt
                    _db.ChangeTracker.Clear();
                    await using var tx = await _db.Database.BeginTransactionAsync();
                    try
                    {
                        // 1) company
                        var tenant = new TenantModel
                        {
                            Name = dto.CompanyName.Trim(),
                            NormalizedName = code,
                            Description = $"Signed up - landing page. Employees: {dto.EmployeesRange}. Phone: {dto.PhoneNumber}",
                            PlanId = plan.Id,
                            SubscriptionStatus = SubscriptionStatusEnum.OnBoarding, // trial
                            CreatedAt = now,
                            UpdatedAt = now,
                        };
                        _db.Tenants.Add(tenant);
                        await _db.SaveChangesAsync();

                        // 2) zero-amount order for the trial (TenantSubscription.OrderId is required)
                        var order = new OrderModel
                        {
                            OrderId = $"T-{tenant.Id}-{now:yyyyMMddHHmmss}",
                            Description = $"{TrialDays}-day free trial ({plan.Name})",
                            TenantId = tenant.Id,
                            PlanId = plan.Id,
                            Amount = 0,
                            // Orders.PaymentResponse is NOT NULL in the database: a trial has no payment
                            PaymentResponse = "{\"type\":\"trial\",\"days\":" + TrialDays + "}",
                            Status = OrderStatus.Success,
                            CreatedAt = now,
                            UpdatedAt = now,
                        };
                        _db.Orders.Add(order);
                        await _db.SaveChangesAsync();

                        // 3) subscription = trial window
                        _db.TenantSubscriptions.Add(new TenantSubscriptionModel
                        {
                            TenantId = tenant.Id,
                            OrderId = order.Id,
                            PlanId = plan.Id,
                            StartDate = now,
                            EndDate = trialEnd,
                            IsPromotional = true,
                            CreatedAt = now,
                            UpdatedAt = now,
                        });
                        await _db.SaveChangesAsync();

                        // 4) first admin of the new company (AppUser rows are tenant-scoped)
                        var _tenantId = _tenant.SetDefualtTenant(tenant.Id);

                        var leaveTypes = new LeaveTypeModel
                        {
                            Name = "General Leave",
                            CreatedAt = now,
                            UpdatedAt = now,
                            Days = 22,
                            PayEvery = 1,
                            TakeAfter = 30,
                            //UpdatedBy = userID,
                            WorkingDaysOnly = false,
                            // CreatedBy = userID,
                            TenantId = _tenantId,
                            ERPCode = "Annual",
                            IsImgRequired = false
                        };
                        _db.LeaveTypes.Add(leaveTypes);
                        await _db.SaveChangesAsync();



                        var admin = new AppUser
                        {
                            UserName = email,
                            Email = email,
                            EmailConfirmed = true,
                            PhoneNumber = dto.PhoneNumber.Trim(),
                            FirstName = dto.FirstName.Trim(),
                            LastName = dto.LastName.Trim(),
                            UniqueId = email, //login "Employee ID" field
                            Status = UserStatus.Active,
                            TenantId = tenant.Id,
                            DateOfJoining = now,
                            LeaveTypeId = leaveTypes.Id,
                            ParentId = null,
                            //Dob = now,
                            CreatedAt = now,
                            UpdatedAt = now,
                        };
                        var created = await _userManager.CreateAsync(admin, dto.Password);
                        if (!created.Succeeded)
                        {
                            await tx.RollbackAsync();
                            return SignupOutcome.Failed(string.Join(" ", created.Errors.Select(e => e.Description)));
                        }
                        var role = await _userManager.AddToRoleAsync(admin, AdminRole);
                        if (!role.Succeeded)
                        {
                            await tx.RollbackAsync();
                            return SignupOutcome.Failed(string.Join(" ", role.Errors.Select(e => e.Description)));
                        }

                        await tx.CommitAsync();
                        await _tenantSrvs.CreateDefualtData(admin.Id, tenant.Id);

                        return SignupOutcome.Ok(tenant.Id, admin.UniqueId);
                    }
                    finally
                    {
                        _tenant.ClearTenant();
                    }
                    // an exception rolls the transaction back when "tx" is disposed; the strategy
                    // retries transient SQL errors and rethrows anything else
                });

                if (!outcome.Success)
                    return Fail(outcome.Error);

                // OPTIONAL (recommended): default workflow types for the new company
                // await _workflowTenantSetup.EnsureAllTypesAsync(outcome.TenantId);

                _logger.LogInformation("LoqaHR signup: tenant {TenantId} ({Code}) plan {PlanId}", outcome.TenantId, code, plan.Id);

                return Ok(new
                {
                    isSuccess = true,
                    message = "",
                    data = new RegisterTenantResultDto
                    {
                        TenantId = outcome.TenantId,
                        CompanyCode = code,
                        Username = outcome.Username,
                        TrialEndsAt = trialEnd,
                    },
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "LoqaHR signup failed for {Code}", code);
                return Fail("landing.signup.errors.generic");
            }
        }

        /// <summary>result of the signup unit of work (returned out of the execution strategy)</summary>
        private sealed record SignupOutcome(bool Success, int TenantId, string Username, string Error)
        {
            public static SignupOutcome Ok(int tenantId, string username) => new(true, tenantId, username, null);
            public static SignupOutcome Failed(string error) => new(false, 0, null, error);
        }

        /// <summary>
        /// Picks the plan row for the requested cycle. The landing page sends the Monthly row id;
        /// when the user chose Yearly, the row with the same name and Type = Yearly is used.
        /// </summary>
        private async Task<PlanModel> ResolvePlanAsync(RegisterTenantDto dto)
        {
            var wanted = string.Equals(dto.BillingCycle, "Yearly", StringComparison.OrdinalIgnoreCase)
                ? PlanType.Yearly
                : PlanType.Monthly;
            var active = _db.Plans.Where(p => p.Status == PlanStatus.Active);

            if (dto.PlanId.HasValue)
            {
                var picked = await active.FirstOrDefaultAsync(p => p.Id == dto.PlanId.Value);
                if (picked == null) return null;
                if (picked.Type == wanted) return picked;
                return await active.FirstOrDefaultAsync(p => p.Name == picked.Name && p.Type == wanted) ?? picked;
            }

            // landing page fallback plans (no Plans rows published yet): cheapest active plan of the cycle
            return await active.Where(p => p.Type == wanted).OrderBy(p => p.Price).FirstOrDefaultAsync()
                ?? await active.OrderBy(p => p.Price).FirstOrDefaultAsync();
        }

        /// <summary>400 with { message } - the Angular HttpService shows "message" (translation keys are translated).</summary>
        private IActionResult Fail(string message) =>
            BadRequest(new { isSuccess = false, message, data = (object)null });
    }
}
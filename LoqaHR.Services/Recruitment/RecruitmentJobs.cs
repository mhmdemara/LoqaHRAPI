using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Recruitment;

/// <summary>
/// Periodic recruitment work (run by RecruitmentJobsHostedService, every few minutes, no request tenant:
/// every query uses IgnoreQueryFilters + the TenantId of the row):
///  - ERP push queue with retries (BR-13: same idempotency key)
///  - offers past their expiry date (BR-11)
///  - verified documents past their expiry date
///  - overdue onboarding tasks: reminder + escalation
/// </summary>
public class RecruitmentJobs
{
    private readonly AppDbContext _db;
    private readonly HiringRepo _hiring;
    private readonly PreEmploymentRepo _pre;
    private readonly OnboardingRepo _onboarding;
    private readonly IOfferRepo _offers;
    private readonly ILogger<RecruitmentJobs>? _logger;

    public RecruitmentJobs(AppDbContext db, HiringRepo hiring, PreEmploymentRepo pre, OnboardingRepo onboarding, IOfferRepo offers, ILogger<RecruitmentJobs>? logger = null)
    {
        _db = db;
        _hiring = hiring;
        _pre = pre;
        _onboarding = onboarding;
        _offers = offers;
        _logger = logger;
    }

    public async Task<string> RunAsync(DateTime now, CancellationToken ct = default)
    {
        int pushed = 0, offers = 0, docs = 0;
        (int reminded, int escalated) tasks = (0, 0);
        try { pushed = await _hiring.PushDueAsync(now, ct); } catch (Exception ex) { _logger?.LogError(ex, "ERP push job failed"); }
        try
        {
            var due = await _db.JobOffers.IgnoreQueryFilters().Include(o => o.Versions)
                .Where(o => o.Status == OfferStatus.Sent || o.Status == OfferStatus.Viewed).ToListAsync(ct);
            foreach (var o in due) if (await _offers.ExpireIfNeededAsync(o)) offers++;
            if (offers > 0) await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex) { _logger?.LogError(ex, "Offer expiry job failed"); }
        try { docs = await _pre.ExpireDocumentsAsync(now); } catch (Exception ex) { _logger?.LogError(ex, "Document expiry job failed"); }
        try { tasks = await _onboarding.RemindOverdueAsync(now); } catch (Exception ex) { _logger?.LogError(ex, "Onboarding reminder job failed"); }
        return $"pushed {pushed}, offers expired {offers}, documents expired {docs}, reminders {tasks.reminded}, escalations {tasks.escalated}";
    }
}

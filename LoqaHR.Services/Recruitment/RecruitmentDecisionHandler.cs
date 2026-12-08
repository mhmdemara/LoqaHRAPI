using System;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

/// <summary>
/// Follow-up of the workflow decisions of the recruitment requests (called by the engine in the same
/// SaveChanges as the decision):
///   - JobRequisitions approved -> HR / recruiters are told a job can be opened (closes the batch 1 gap)
///   - HiringRecommendations approved / rejected -> recruiter told
///   - JobOffers (one version) approved -> letter snapshot, older versions superseded, offer Approved
///                             rejected / cancelled -> offer back to Draft so HR can change it
/// </summary>
public class RecruitmentDecisionHandler : IWorkflowDecisionHandler
{
    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;

    public RecruitmentDecisionHandler(RecruitmentCore core)
    {
        _core = core;
        _db = core.Db;
    }

    public bool Handles(string targetEntity) =>
        targetEntity is RequisitionRepo.WorkflowEntity or SelectionRepo.WorkflowEntity or OfferRepo.WorkflowEntity;

    public async Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId)
    {
        switch (targetEntity)
        {
            case RequisitionRepo.WorkflowEntity:
                await RequisitionAsync(entityId, status, actionByUserId);
                break;
            case SelectionRepo.WorkflowEntity:
                await RecommendationAsync(entityId, status, actionByUserId);
                break;
            case OfferRepo.WorkflowEntity:
                await OfferVersionAsync(entityId, status, actionByUserId);
                break;
        }
    }

    private async Task RequisitionAsync(int id, RequestStatus status, int? by)
    {
        var r = await _db.JobRequisitions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return;
        _core.Audit(RecruitmentEntity.Requisition, id, status == RequestStatus.Approved ? "Approved" : status.ToString(), by,
            "PendingApproval", r.Status.ToString(), tenantId: r.TenantId);
        if (status != RequestStatus.Approved) return;
        string msg = $"Job requisition {r.RequisitionNumber} ({r.JobTitle}) is approved: a job opening can be created";
        await _core.NotifyRoleAsync("hr", msg);
        await _core.NotifyRoleAsync(RecruitmentCore.RecruiterRole, msg);
    }

    private async Task RecommendationAsync(int id, RequestStatus status, int? by)
    {
        var r = await _db.HiringRecommendations.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return;
        _core.Audit(RecruitmentEntity.HiringRecommendation, id, status == RequestStatus.Approved ? "Approved" : status.ToString(), by,
            "PendingApproval", r.Status.ToString(), tenantId: r.TenantId);
        var o = await _db.JobOpenings.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == r.JobOpeningId);
        string msg = status == RequestStatus.Approved
            ? $"Hiring recommendation {r.RecommendationNumber} is approved: the offer can be prepared"
            : $"Hiring recommendation {r.RecommendationNumber} was {status.ToString().ToLowerInvariant()}";
        foreach (var uid in new[] { r.CreatedBy, o?.RecruiterId }.Where(x => x.HasValue && x != by).Distinct())
            await _core.NotifyAsync(uid, msg);
    }

    private async Task OfferVersionAsync(int versionId, RequestStatus status, int? by)
    {
        var v = await _db.JobOfferVersions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == versionId);
        if (v == null) return;
        var offer = await _db.JobOffers.IgnoreQueryFilters().Include(x => x.Versions).FirstOrDefaultAsync(x => x.Id == v.OfferId);
        if (offer == null) return;
        if (offer.Versions.All(x => x.Id != v.Id)) offer.Versions.Add(v);

        if (status == RequestStatus.Approved)
        {
            // BR-10: the approved version is frozen with its letter; older approved versions are superseded
            var (en, ar) = await OfferLetter.RenderAsync(_db, offer, v);
            v.LetterHtmlEn = en;
            v.LetterHtmlAr = ar;
            foreach (var old in offer.Versions.Where(x => x.Id != v.Id && x.Status == OfferVersionStatus.Approved)) old.Status = OfferVersionStatus.Superseded;
            if (offer.Status is OfferStatus.PendingApproval or OfferStatus.Draft) offer.Status = OfferStatus.Approved;
        }
        else if (offer.Status == OfferStatus.PendingApproval)
        {
            offer.Status = OfferStatus.Draft;
        }
        _core.Audit(RecruitmentEntity.Offer, offer.Id, status == RequestStatus.Approved ? "Approved" : status.ToString(), by,
            "PendingApproval", offer.Status.ToString(), details: $"v{v.VersionNo}", tenantId: offer.TenantId);

        var o = await _db.JobOpenings.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == offer.JobOpeningId);
        string msg = status == RequestStatus.Approved
            ? $"Offer {offer.OfferNumber} v{v.VersionNo} is approved: it can be sent to the candidate"
            : $"Offer {offer.OfferNumber} v{v.VersionNo} was {status.ToString().ToLowerInvariant()}";
        foreach (var uid in new[] { v.CreatedBy, o?.RecruiterId }.Where(x => x.HasValue && x != by).Distinct())
            await _core.NotifyAsync(uid, msg);
    }
}

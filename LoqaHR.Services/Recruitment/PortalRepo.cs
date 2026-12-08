using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.EmailSender;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Recruitment;

public interface IPortalRepo
{
    Task<ResponseDTO> GetCompany(string code);
    Task<ResponseDTO> GetFilters(string code);
    Task<ResponseDTO> GetJobs(string code, PortalJobFilterDto filter, CandidateIdentity? candidate);
    Task<ResponseDTO> GetJob(string code, string reference, CandidateIdentity? candidate);

    Task<ResponseDTO> RequestCode(string code, RequestCodeDto model);
    Task<ResponseDTO> VerifyCode(string code, VerifyCodeDto model);

    Task<ResponseDTO> GetProfile(CandidateIdentity me);
    Task<ResponseDTO> SaveProfile(CandidateIdentity me, CandidateProfileDto model);
    Task<ResponseDTO> UploadFile(CandidateIdentity me, RecruitmentFileCategory category, Stream content, string fileName, long length);
    Task<ResponseDTO> DeleteFile(CandidateIdentity me, int fileId);
    Task<(RecruitmentFileModel File, Stream Content)?> DownloadFile(CandidateIdentity me, int fileId);

    Task<ResponseDTO> Apply(CandidateIdentity me, PortalApplyDto model);
    Task<ResponseDTO> MyApplications(CandidateIdentity me);
    Task<ResponseDTO> Withdraw(CandidateIdentity me, int applicationId, string? reason);
}

/// <summary>
/// Public careers portal. Runs WITHOUT an employee login: every query uses IgnoreQueryFilters()
/// with an explicit "TenantId == company" condition, and the company comes from the URL code
/// (anonymous pages) or from the candidate token (logged in pages).
/// Candidates log in with a one-time code sent by email: no password is stored.
/// </summary>
public class PortalRepo : IPortalRepo
{
    public const string ConsentVersion = "1.0";
    private const int CodeMinutes = 10;
    private const int MaxAttempts = 5;
    private const int MaxCodesPerHour = 5;
    private static readonly TimeSpan ResendDelay = TimeSpan.FromSeconds(60);

    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;
    private readonly IRecruitmentFileService _files;
    private readonly ICandidateTokenService _tokens;
    private readonly IAppEmailSender _email;
    private readonly ILogger<PortalRepo>? _logger;

    private readonly RecruitmentMessaging? _msg;

    public PortalRepo(RecruitmentCore core, IRecruitmentFileService files, ICandidateTokenService tokens, IAppEmailSender email, ILogger<PortalRepo>? logger = null,
        RecruitmentMessaging? msg = null)
    {
        _msg = msg;
        _core = core;
        _db = core.Db;
        _files = files;
        _tokens = tokens;
        _email = email;
        _logger = logger;
    }

    // ------------------------------------------------------------------ company / jobs (anonymous)

    private async Task<(int Id, string Code, string Name, string? Logo)?> CompanyAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 20) return null;
        var c = code.Trim().ToUpperInvariant();
        var t = await _db.Tenants.IgnoreQueryFilters().Where(x => x.NormalizedName == c)
            .Select(x => new { x.Id, x.NormalizedName, x.Name, x.LogURL }).FirstOrDefaultAsync();
        return t == null ? null : (t.Id, t.NormalizedName.ToLowerInvariant(), t.Name, t.LogURL);
    }

    public async Task<ResponseDTO> GetCompany(string code)
    {
        var c = await CompanyAsync(code);
        if (c == null) return ResponseDTO.Error("Company not found");
        return ResponseDTO.Succeeded("Done", new PortalCompanyDto { Id = c.Value.Id, Code = c.Value.Code, Name = c.Value.Name, LogoUrl = c.Value.Logo });
    }

    private IQueryable<JobOpeningModel> OpenJobs(int tenantId)
    {
        var today = DateTime.UtcNow.Date;
        return _db.JobOpenings.IgnoreQueryFilters()
            .Where(o => o.TenantId == tenantId && o.Status == JobOpeningStatus.Published && o.IsPublic
                        && (o.PublishDate == null || o.PublishDate <= today)
                        && (o.CloseDate == null || o.CloseDate >= today));
    }

    public async Task<ResponseDTO> GetFilters(string code)
    {
        var c = await CompanyAsync(code);
        if (c == null) return ResponseDTO.Error("Company not found");
        var jobs = await OpenJobs(c.Value.Id).Select(o => new { o.DepartmentCode, o.BranchId }).ToListAsync();
        var branches = await _core.BranchNamesAsync(jobs.Select(j => j.BranchId), c.Value.Id);
        return ResponseDTO.Succeeded("Done", new PortalFiltersDto
        {
            Departments = jobs.Select(j => j.DepartmentCode).Where(d => !string.IsNullOrWhiteSpace(d)).Distinct().OrderBy(d => d)
                .Select(d => new LookupItemDto { Value = d, Name = RecruitmentCore.DepartmentName(d)! }).ToList(),
            Branches = branches.OrderBy(b => b.Value).Select(b => new LookupItemDto { Value = b.Key.ToString(), Name = b.Value }).ToList()
        });
    }

    public async Task<ResponseDTO> GetJobs(string code, PortalJobFilterDto f, CandidateIdentity? me)
    {
        var c = await CompanyAsync(code);
        if (c == null) return ResponseDTO.Error("Company not found");
        var q = OpenJobs(c.Value.Id);
        if (!string.IsNullOrWhiteSpace(f.DepartmentCode)) q = q.Where(o => o.DepartmentCode == f.DepartmentCode);
        if (f.BranchId.HasValue) q = q.Where(o => o.BranchId == f.BranchId);
        if (f.EmploymentType.HasValue) q = q.Where(o => o.EmploymentType == f.EmploymentType);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(o => o.Title.Contains(s) || (o.TitleAr != null && o.TitleAr.Contains(s)) || o.JobTitle.Contains(s) || (o.WorkLocation != null && o.WorkLocation.Contains(s)));
        }
        int total = await q.CountAsync();
        int size = Math.Clamp(f.PageSize, 1, 50);
        int page = Math.Max(f.PageIndex, 1);
        var rows = await q.OrderByDescending(o => o.PublishedAt).ThenByDescending(o => o.Id).Skip((page - 1) * size).Take(size).ToListAsync();
        var list = await ToPortalJobs(rows, c.Value.Id, me, withText: false);
        return ResponseDTO.SuccessPaginatedRes(list, total, page, size);
    }

    public async Task<ResponseDTO> GetJob(string code, string reference, CandidateIdentity? me)
    {
        var c = await CompanyAsync(code);
        if (c == null) return ResponseDTO.Error("Company not found");
        var o = await OpenJobs(c.Value.Id).FirstOrDefaultAsync(x => x.ReferenceNumber == reference);
        if (o == null) return ResponseDTO.Error("This job is no longer available");
        return ResponseDTO.Succeeded("Done", (await ToPortalJobs(new List<JobOpeningModel> { o }, c.Value.Id, me, withText: true))[0]);
    }

    private async Task<List<PortalJobDto>> ToPortalJobs(List<JobOpeningModel> rows, int tenantId, CandidateIdentity? me, bool withText)
    {
        var branches = await _core.BranchNamesAsync(rows.Select(r => r.BranchId), tenantId);
        var applied = new HashSet<int>();
        if (me != null && me.TenantId == tenantId)
        {
            var ids = rows.Select(r => r.Id).ToList();
            applied = (await _db.JobApplications.IgnoreQueryFilters()
                .Where(a => a.TenantId == tenantId && a.CandidateId == me.CandidateId && ids.Contains(a.JobOpeningId) && a.Stage != ApplicationStage.Withdrawn)
                .Select(a => a.JobOpeningId).ToListAsync()).ToHashSet();
        }
        return rows.Select(o => new PortalJobDto
        {
            ReferenceNumber = o.ReferenceNumber,
            Title = o.Title,
            TitleAr = o.TitleAr,
            DepartmentName = RecruitmentCore.DepartmentName(o.DepartmentCode),
            BranchName = RecruitmentCore.Name(branches, o.BranchId),
            WorkLocation = o.WorkLocation,
            EmploymentType = o.EmploymentType,
            MinExperienceYears = o.MinExperienceYears,
            SalaryFrom = o.ShowSalary ? o.SalaryFrom : null,
            SalaryTo = o.ShowSalary ? o.SalaryTo : null,
            PublishDate = o.PublishDate,
            CloseDate = o.CloseDate,
            Description = withText ? o.Description : Short(o.Description),
            DescriptionAr = withText ? o.DescriptionAr : Short(o.DescriptionAr),
            Requirements = withText ? o.Requirements : null,
            AlreadyApplied = applied.Contains(o.Id)
        }).ToList();
    }

    private static string? Short(string? s) => s == null ? null : s.Length <= 220 ? s : s[..220] + "…";

    // ------------------------------------------------------------------ one-time code login

    public async Task<ResponseDTO> RequestCode(string code, RequestCodeDto m)
    {
        var c = await CompanyAsync(code);
        if (c == null) return ResponseDTO.Error("Company not found");
        var email = CandidateProfile.NormalizeEmail(m.Email);
        if (!CandidateProfile.IsEmail(email)) return ResponseDTO.Error("Enter a valid email");
        int tenantId = c.Value.Id;

        var now = DateTime.UtcNow;
        var recent = await _db.CandidateLoginCodes.IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.Email == email && x.CreatedAt > now.AddHours(-1))
            .OrderByDescending(x => x.CreatedAt).ToListAsync();
        if (recent.Count >= MaxCodesPerHour) return ResponseDTO.Error("Too many codes were requested. Try again later.");
        if (recent.Count > 0 && now - recent[0].CreatedAt < ResendDelay) return ResponseDTO.Error("Wait one minute before asking for a new code.");

        var anonymized = await _db.Candidates.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId && x.Email == email && x.IsAnonymized);
        if (anonymized) return ResponseDTO.Error("This email can not be used.");

        // older codes stop working
        foreach (var old in recent.Where(x => x.UsedAt == null)) old.UsedAt = now;

        string otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _db.CandidateLoginCodes.Add(new CandidateLoginCodeModel
        {
            Email = email,
            CodeHash = Hash(otp, email, tenantId),
            ExpiresAt = now.AddMinutes(CodeMinutes),
            TenantId = tenantId,
            CreatedAt = now,
            UpdatedAt = now
        });
        await _db.SaveChangesAsync();

        bool ar = string.Equals(m.Lang, "ar", StringComparison.OrdinalIgnoreCase);
        string company = WebUtility.HtmlEncode(c.Value.Name);
        string subject = ar ? $"رمز الدخول إلى بوابة التوظيف - {c.Value.Name}" : $"Your {c.Value.Name} careers login code";
        string body = ar
            ? $"<div dir=\"rtl\" style=\"font-family:Tahoma,Arial\"><p>رمز الدخول إلى بوابة التوظيف في {company}:</p><h2 style=\"letter-spacing:4px\">{otp}</h2><p>الرمز صالح لمدة {CodeMinutes} دقائق. إذا لم تطلب هذا الرمز تجاهل هذه الرسالة.</p></div>"
            : $"<div style=\"font-family:Arial\"><p>Your login code for the {company} careers portal:</p><h2 style=\"letter-spacing:4px\">{otp}</h2><p>The code is valid for {CodeMinutes} minutes. If you did not ask for it, ignore this email.</p></div>";
        try
        {
            await _email.SendEmailAsync(email, subject, body);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Careers login code email failed");
            return ResponseDTO.Error("The email could not be sent. Try again later.");
        }
        return ResponseDTO.Succeeded("A login code was sent to your email", new { ExpiresInMinutes = CodeMinutes });
    }

    public async Task<ResponseDTO> VerifyCode(string code, VerifyCodeDto m)
    {
        var c = await CompanyAsync(code);
        if (c == null) return ResponseDTO.Error("Company not found");
        int tenantId = c.Value.Id;
        var email = CandidateProfile.NormalizeEmail(m.Email);
        var otp = (m.Code ?? "").Trim();
        var now = DateTime.UtcNow;

        var row = await _db.CandidateLoginCodes.IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.Email == email && x.UsedAt == null && x.ExpiresAt > now)
            .OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync();
        if (row == null) return ResponseDTO.Error("The code is not valid or has expired. Ask for a new code.");
        if (row.Attempts >= MaxAttempts) return ResponseDTO.Error("Too many wrong attempts. Ask for a new code.");

        var expected = Encoding.ASCII.GetBytes(row.CodeHash);
        var given = Encoding.ASCII.GetBytes(Hash(otp, email, tenantId));
        if (otp.Length != 6 || !CryptographicOperations.FixedTimeEquals(expected, given))
        {
            row.Attempts++;
            if (row.Attempts >= MaxAttempts) row.UsedAt = now;
            await _db.SaveChangesAsync();
            return ResponseDTO.Error("The code is not correct");
        }
        row.UsedAt = now;

        var cand = await _db.Candidates.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Email == email);
        bool isNew = cand == null;
        if (cand == null)
        {
            cand = new CandidateModel
            {
                CandidateNumber = await _core.NextNumberAsync("CAN", tenantId),
                Email = email,
                FullName = "",
                Source = CandidateSource.CareersPortal,
                TenantId = tenantId,
                CreatedAt = now
            };
            _db.Candidates.Add(cand);
        }
        if (cand.IsAnonymized) return ResponseDTO.Error("This email can not be used.");
        cand.EmailVerifiedAt ??= now;
        cand.LastLoginAt = now;
        cand.UpdatedAt = now;
        await _db.SaveChangesAsync();
        if (isNew)
        {
            _core.Audit(RecruitmentEntity.Candidate, cand.Id, "RegisteredOnPortal", null, candidateId: cand.Id, tenantId: tenantId);
            await _db.SaveChangesAsync();
        }

        var (token, exp) = _tokens.Create(cand.Id, tenantId, email);
        return ResponseDTO.Succeeded("Done", new CandidateLoginResultDto
        {
            Token = token,
            ExpiresAt = exp,
            CandidateId = cand.Id,
            Email = email,
            FullName = string.IsNullOrWhiteSpace(cand.FullName) ? null : cand.FullName,
            ProfileCompleted = IsProfileComplete(cand)
        });
    }

    public static string Hash(string otp, string email, int tenantId)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{otp}:{email}:{tenantId}"));
        return Convert.ToHexString(bytes);
    }

    private static bool IsProfileComplete(CandidateModel c) => !string.IsNullOrWhiteSpace(c.FullName) && !string.IsNullOrWhiteSpace(c.Mobile);

    // ------------------------------------------------------------------ profile (candidate)

    private Task<CandidateModel?> MeAsync(CandidateIdentity me, bool withChildren = false)
    {
        var q = _db.Candidates.IgnoreQueryFilters().Where(x => x.Id == me.CandidateId && x.TenantId == me.TenantId && !x.IsAnonymized);
        if (withChildren) q = q.Include(x => x.Educations).Include(x => x.Experiences).Include(x => x.Skills);
        return q.FirstOrDefaultAsync();
    }

    public async Task<ResponseDTO> GetProfile(CandidateIdentity me)
    {
        var c = await MeAsync(me, withChildren: true);
        if (c == null) return ResponseDTO.Error("Profile not found");
        var d = new CandidateDto { CandidateNumber = c.CandidateNumber, ConsentAt = c.ConsentAt, CreatedAt = c.CreatedAt };
        CandidateProfile.ToDto(c, d);
        d.Files = await _files.ListAsync(RecruitmentEntity.Candidate, c.Id, ignoreFilters: true);
        d.HasCv = d.Files.Any(f => f.Category == RecruitmentFileCategory.Cv);
        return ResponseDTO.Succeeded("Done", d);
    }

    public async Task<ResponseDTO> SaveProfile(CandidateIdentity me, CandidateProfileDto m)
    {
        var c = await MeAsync(me, withChildren: true);
        if (c == null) return ResponseDTO.Error("Profile not found");
        m.Email = c.Email;   // the login email can not be changed here
        var errors = CandidateProfile.Validate(m);
        if (string.IsNullOrWhiteSpace(m.Mobile)) errors.Add("Mobile is required");
        if (errors.Count > 0) return ResponseDTO.ErrorData("Invalid profile", errors);
        CandidateProfile.Apply(_db, m, c);
        _core.Audit(RecruitmentEntity.Candidate, c.Id, "ProfileUpdated", null, candidateId: c.Id, tenantId: c.TenantId);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Profile saved");
    }

    public async Task<ResponseDTO> UploadFile(CandidateIdentity me, RecruitmentFileCategory category, Stream content, string fileName, long length)
    {
        if ((int)category < 10) return ResponseDTO.Error("This file category is not allowed");
        var c = await MeAsync(me);
        if (c == null) return ResponseDTO.Error("Profile not found");
        int count = await _db.RecruitmentFiles.IgnoreQueryFilters().CountAsync(f => f.TenantId == me.TenantId && f.Entity == RecruitmentEntity.Candidate && f.EntityId == c.Id && !f.IsDeleted);
        if (count >= 15) return ResponseDTO.Error("You reached the maximum number of files. Delete an old file first.");

        var res = await _files.SaveAsync(RecruitmentEntity.Candidate, c.Id, category, content, fileName, length, me.TenantId, null, c.Id);
        if (!res.Ok) return ResponseDTO.Error(res.Error!);

        // one current CV: the previous one is replaced
        if (category == RecruitmentFileCategory.Cv)
        {
            var oldCvs = await _db.RecruitmentFiles.IgnoreQueryFilters()
                .Where(f => f.TenantId == me.TenantId && f.Entity == RecruitmentEntity.Candidate && f.EntityId == c.Id && f.Category == RecruitmentFileCategory.Cv && !f.IsDeleted)
                .ToListAsync();
            foreach (var f in oldCvs.Where(f => f != res.File)) f.IsDeleted = true;
        }
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Candidate, c.Id, "FileAdded", null, candidateId: c.Id, details: $"{category}: {res.File!.FileName}", tenantId: me.TenantId);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Uploaded", RecFiles.ToDto(res.File));
    }

    public async Task<ResponseDTO> DeleteFile(CandidateIdentity me, int fileId)
    {
        var f = await OwnFileAsync(me, fileId);
        if (f == null) return ResponseDTO.Error("File not found");
        f.IsDeleted = true;
        f.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Deleted");
    }

    public async Task<(RecruitmentFileModel File, Stream Content)?> DownloadFile(CandidateIdentity me, int fileId)
    {
        // batch 3: also the pre-employment documents the candidate uploaded
        var f = await OwnFileAsync(me, fileId) ?? await _db.RecruitmentFiles.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == fileId && x.TenantId == me.TenantId
            && x.Entity == RecruitmentEntity.PreEmploymentItem && x.UploadedByCandidateId == me.CandidateId && !x.IsDeleted);
        return f == null ? null : await _files.OpenAsync(f);
    }

    private Task<RecruitmentFileModel?> OwnFileAsync(CandidateIdentity me, int fileId) =>
        _db.RecruitmentFiles.IgnoreQueryFilters().FirstOrDefaultAsync(f => f.Id == fileId && f.TenantId == me.TenantId
                                                                          && f.Entity == RecruitmentEntity.Candidate && f.EntityId == me.CandidateId && !f.IsDeleted);

    // ------------------------------------------------------------------ applications (candidate)

    public async Task<ResponseDTO> Apply(CandidateIdentity me, PortalApplyDto m)
    {
        var c = await MeAsync(me);
        if (c == null) return ResponseDTO.Error("Profile not found");
        var o = await OpenJobs(me.TenantId).FirstOrDefaultAsync(x => x.ReferenceNumber == m.JobReference);
        if (o == null) return ResponseDTO.Error("This job is no longer available");

        var errors = new List<string>();
        if (!IsProfileComplete(c)) errors.Add("Complete your profile (name and mobile) before applying");
        bool hasCv = await _db.RecruitmentFiles.IgnoreQueryFilters().AnyAsync(f => f.TenantId == me.TenantId && f.Entity == RecruitmentEntity.Candidate
                                                                                     && f.EntityId == c.Id && f.Category == RecruitmentFileCategory.Cv && !f.IsDeleted);
        if (!hasCv) errors.Add("Upload your CV before applying");
        if (!m.AcceptPrivacyPolicy && c.ConsentAt == null) errors.Add("You must accept the privacy policy");
        if (errors.Count > 0) return ResponseDTO.ErrorData("You can not apply yet", errors);

        if (m.AcceptPrivacyPolicy && (c.ConsentAt == null || c.ConsentVersion != ConsentVersion))
        {
            c.ConsentAt = DateTime.UtcNow;
            c.ConsentVersion = ConsentVersion;
        }

        // the campaign code of a channel tells where the candidate came from
        var source = CandidateSource.CareersPortal;
        string? campaign = RecruitmentCore.Trim(m.CampaignCode, 100);
        if (campaign != null)
        {
            var ch = await _db.JobOpeningChannels.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.JobOpeningId == o.Id && x.CampaignCode == campaign);
            if (ch != null) source = SourceOf(ch.Channel);
        }

        var (app, reactivated, error) = await ApplicationStages.CreateOrReactivateAsync(_db, _core, c, o, source, campaign, null,
            m.CoverLetter, null, c.Id, ignoreFilters: true);
        if (app == null) return ResponseDTO.Error("You already applied to this job");
        await _db.SaveChangesAsync();
        await _core.FlushPendingAuditsAsync();

        if (o.RecruiterId.HasValue) await _core.NotifyAsync(o.RecruiterId, $"New application {app.ApplicationNumber} on {o.ReferenceNumber} - {o.Title}");
        try
        {
            await _email.SendEmailAsync(c.Email, $"Application received - {o.Title}",
                $"<p>Dear {WebUtility.HtmlEncode(c.FullName)},</p><p>We received your application <b>{app.ApplicationNumber}</b> for <b>{WebUtility.HtmlEncode(o.Title)}</b> ({o.ReferenceNumber}). You can follow its status on the careers portal.</p>");
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Application confirmation email failed");
        }
        return ResponseDTO.Succeeded(reactivated ? "Your application was submitted again" : "Your application was submitted", new { app.Id, app.ApplicationNumber });
    }

    public async Task<ResponseDTO> MyApplications(CandidateIdentity me)
    {
        var apps = await _db.JobApplications.IgnoreQueryFilters()
            .Where(a => a.TenantId == me.TenantId && a.CandidateId == me.CandidateId)
            .OrderByDescending(a => a.AppliedAt).ToListAsync();
        var openingIds = apps.Select(a => a.JobOpeningId).ToList();
        var jobs = (await _db.JobOpenings.IgnoreQueryFilters().Where(o => o.TenantId == me.TenantId && openingIds.Contains(o.Id))
            .Select(o => new { o.Id, o.ReferenceNumber, o.Title, o.TitleAr }).ToListAsync()).ToDictionary(o => o.Id);
        // batch 2: interviews (not cancelled ones of the past) and the offer sent to the candidate
        var appIds = apps.Select(a => a.Id).ToList();
        var interviews = await _db.Interviews.IgnoreQueryFilters()
            .Where(i => i.TenantId == me.TenantId && appIds.Contains(i.ApplicationId) && i.Status != InterviewStatus.NoShow)
            .OrderBy(i => i.ScheduledAt).ToListAsync();
        var offers = await _db.JobOffers.IgnoreQueryFilters()
            .Where(o => o.TenantId == me.TenantId && o.CandidateId == me.CandidateId && o.SentAt != null)
            .OrderByDescending(o => o.Id).Select(o => new { o.Id, o.ApplicationId, o.Status }).ToListAsync();
        return ResponseDTO.Succeeded("Done", apps.Select(a =>
        {
            var offer = offers.FirstOrDefault(o => o.ApplicationId == a.Id);
            return new PortalApplicationDto
            {
                Id = a.Id,
                ApplicationNumber = a.ApplicationNumber,
                JobReference = jobs.TryGetValue(a.JobOpeningId, out var j) ? j.ReferenceNumber : "",
                JobTitle = j?.Title ?? "",
                JobTitleAr = j?.TitleAr,
                AppliedAt = a.AppliedAt,
                PublicStatus = ApplicationStages.PublicStatus(a.Stage),
                StatusDate = a.StageChangedAt,
                CanWithdraw = ApplicationStages.CandidateCanWithdraw(a.Stage) && a.Stage is not (ApplicationStage.OfferSent),
                Interviews = interviews.Where(i => i.ApplicationId == a.Id && (i.Status == InterviewStatus.Scheduled || i.ScheduledAt > DateTime.UtcNow.AddDays(-30)))
                    .Select(i => new PortalInterviewDto
                    {
                        Id = i.Id, JobTitle = j?.Title ?? "", Type = i.Type, Mode = i.Mode, Status = i.Status,
                        ScheduledAt = DateTime.SpecifyKind(i.ScheduledAt, DateTimeKind.Utc), DurationMinutes = i.DurationMinutes,
                        Location = i.Location, MeetingUrl = i.Status == InterviewStatus.Scheduled ? i.MeetingUrl : null, Notes = i.CandidateNotes,
                        IcsUrl = i.Status == InterviewStatus.Scheduled ? (_msg?.IcsUrl(i) ?? _msg?.IcsPath(i)) : null
                    }).ToList(),
                OfferId = offer?.Id,
                OfferStatus = offer?.Status
            };
        }).ToList());
    }

    public async Task<ResponseDTO> Withdraw(CandidateIdentity me, int applicationId, string? reason)
    {
        var a = await _db.JobApplications.IgnoreQueryFilters().Include(x => x.JobOpening)
            .FirstOrDefaultAsync(x => x.Id == applicationId && x.TenantId == me.TenantId && x.CandidateId == me.CandidateId);
        if (a == null) return ResponseDTO.Error("Application not found");
        if (!ApplicationStages.CandidateCanWithdraw(a.Stage)) return ResponseDTO.Error("This application can not be withdrawn");
        if (a.Stage == ApplicationStage.OfferSent) return ResponseDTO.Error("Please answer the job offer instead");
        var from = a.Stage;
        var now = DateTime.UtcNow;
        if (from == ApplicationStage.OnHold) a.PreviousStage = null;
        a.Stage = ApplicationStage.Withdrawn;
        a.StageChangedAt = now;
        a.WithdrawnAt = now;
        a.LastStageReason = RecruitmentCore.Trim(reason, 1000) ?? "Withdrawn by the candidate";
        a.UpdatedAt = now;
        _core.Audit(RecruitmentEntity.Application, a.Id, "WithdrawnByCandidate", null, from.ToString(), "Withdrawn", reason, me.CandidateId, tenantId: me.TenantId);
        await _db.SaveChangesAsync();
        if (a.JobOpening?.RecruiterId != null)
            await _core.NotifyAsync(a.JobOpening.RecruiterId, $"Application {a.ApplicationNumber} was withdrawn by the candidate");
        return ResponseDTO.Succeeded("Application withdrawn");
    }

    private static CandidateSource SourceOf(PostingChannel ch) => ch switch
    {
        PostingChannel.LinkedIn => CandidateSource.LinkedIn,
        PostingChannel.JobBoard => CandidateSource.JobBoard,
        PostingChannel.Referral => CandidateSource.Referral,
        PostingChannel.Agency => CandidateSource.Agency,
        PostingChannel.Internal => CandidateSource.Internal,
        _ => CandidateSource.CareersPortal
    };
}

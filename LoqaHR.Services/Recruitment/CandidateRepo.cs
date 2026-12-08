using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

/// <summary>Profile fields shared by the internal screens and the careers portal.</summary>
public static class CandidateProfile
{
    private static readonly Regex EmailRx = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public static string NormalizeEmail(string? email) => (email ?? "").Trim().ToLowerInvariant();

    public static string? NormalizeMobile(string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile)) return null;
        var digits = new string(mobile.Where(c => char.IsDigit(c) || c == '+').ToArray());
        return digits.Length == 0 ? null : digits;
    }

    public static bool IsEmail(string email) => email.Length <= 256 && EmailRx.IsMatch(email);

    public static List<string> Validate(CandidateProfileDto m, bool emailRequired = true)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(m.FullName)) e.Add("Full name is required");
        var email = NormalizeEmail(m.Email);
        if (emailRequired && !IsEmail(email)) e.Add("A valid email is required");
        if (m.DateOfBirth.HasValue && (m.DateOfBirth.Value > DateTime.UtcNow.AddYears(-15) || m.DateOfBirth.Value < DateTime.UtcNow.AddYears(-80)))
            e.Add("Date of birth is not valid");
        if (m.TotalExperienceYears is < 0 or > 60) e.Add("Experience years is not valid");
        if (m.ExpectedSalary < 0) e.Add("Expected salary can not be negative");
        if (m.NoticePeriodDays is < 0 or > 365) e.Add("Notice period is not valid");
        if (!string.IsNullOrWhiteSpace(m.LinkedInUrl) && !Uri.TryCreate(m.LinkedInUrl, UriKind.Absolute, out _)) e.Add("LinkedIn link is not valid");
        if (m.Educations.Count > 20 || m.Experiences.Count > 30 || m.Skills.Count > 60) e.Add("Too many lines");
        if (m.Educations.Any(x => string.IsNullOrWhiteSpace(x.Degree))) e.Add("Degree is required in each education line");
        if (m.Experiences.Any(x => string.IsNullOrWhiteSpace(x.Company) || string.IsNullOrWhiteSpace(x.Position))) e.Add("Company and position are required in each experience line");
        if (m.Experiences.Any(x => x.FromDate.HasValue && x.ToDate.HasValue && x.ToDate < x.FromDate)) e.Add("Experience end date is before its start date");
        if (m.Skills.Any(x => string.IsNullOrWhiteSpace(x.Name))) e.Add("Name is required in each skill line");
        return e;
    }

    /// <summary>Copies the profile (children are replaced). Email and source are handled by the caller.</summary>
    public static void Apply(AppDbContext db, CandidateProfileDto m, CandidateModel c)
    {
        c.FullName = m.FullName.Trim();
        c.Mobile = NormalizeMobile(m.Mobile);
        c.DateOfBirth = m.DateOfBirth?.Date;
        c.Nationality = RecruitmentCore.Trim(m.Nationality, 60);
        c.City = RecruitmentCore.Trim(m.City, 80);
        c.Country = RecruitmentCore.Trim(m.Country, 80);
        c.CurrentJobTitle = RecruitmentCore.Trim(m.CurrentJobTitle, 120);
        c.CurrentEmployer = RecruitmentCore.Trim(m.CurrentEmployer, 150);
        c.TotalExperienceYears = m.TotalExperienceYears;
        c.ExpectedSalary = m.ExpectedSalary;
        c.NoticePeriodDays = m.NoticePeriodDays;
        c.AvailabilityDate = m.AvailabilityDate?.Date;
        c.LinkedInUrl = RecruitmentCore.Trim(m.LinkedInUrl, 300);
        c.UpdatedAt = DateTime.UtcNow;

        var now = DateTime.UtcNow;
        foreach (var x in c.Educations.ToList()) { c.Educations.Remove(x); if (x.Id > 0) db.CandidateEducations.Remove(x); }
        foreach (var x in c.Experiences.ToList()) { c.Experiences.Remove(x); if (x.Id > 0) db.CandidateExperiences.Remove(x); }
        foreach (var x in c.Skills.ToList()) { c.Skills.Remove(x); if (x.Id > 0) db.CandidateSkills.Remove(x); }

        foreach (var x in m.Educations)
            Add(db.CandidateEducations, c.Educations, new CandidateEducationModel
            {
                Candidate = c, CandidateId = c.Id, TenantId = c.TenantId, CreatedAt = now, UpdatedAt = now,
                Degree = x.Degree.Trim(), University = RecruitmentCore.Trim(x.University, 150), Major = RecruitmentCore.Trim(x.Major, 120),
                GraduationYear = x.GraduationYear, Gpa = RecruitmentCore.Trim(x.Gpa, 20)
            }, c.Id > 0);
        foreach (var x in m.Experiences)
            Add(db.CandidateExperiences, c.Experiences, new CandidateExperienceModel
            {
                Candidate = c, CandidateId = c.Id, TenantId = c.TenantId, CreatedAt = now, UpdatedAt = now,
                Company = x.Company.Trim(), Position = x.Position.Trim(), FromDate = x.FromDate?.Date, ToDate = x.ToDate?.Date,
                Responsibilities = RecruitmentCore.Trim(x.Responsibilities, 2000), ReasonForLeaving = RecruitmentCore.Trim(x.ReasonForLeaving, 300)
            }, c.Id > 0);
        foreach (var x in m.Skills)
            Add(db.CandidateSkills, c.Skills, new CandidateSkillModel
            {
                Candidate = c, CandidateId = c.Id, TenantId = c.TenantId, CreatedAt = now, UpdatedAt = now,
                Kind = x.Kind, Name = x.Name.Trim(), Level = RecruitmentCore.Trim(x.Level, 60), Issuer = RecruitmentCore.Trim(x.Issuer, 150), ExpiresOn = x.ExpiresOn?.Date
            }, c.Id > 0);
    }

    private static void Add<T>(DbSet<T> set, ICollection<T> list, T item, bool existingParent) where T : class
    {
        list.Add(item);
        if (existingParent) set.Add(item);
    }

    public static void ToDto(CandidateModel c, CandidateProfileDto d)
    {
        d.Id = c.Id;
        d.FullName = c.FullName;
        d.Email = c.Email;
        d.Mobile = c.Mobile;
        d.DateOfBirth = c.DateOfBirth;
        d.Nationality = c.Nationality;
        d.City = c.City;
        d.Country = c.Country;
        d.CurrentJobTitle = c.CurrentJobTitle;
        d.CurrentEmployer = c.CurrentEmployer;
        d.TotalExperienceYears = c.TotalExperienceYears;
        d.ExpectedSalary = c.ExpectedSalary;
        d.NoticePeriodDays = c.NoticePeriodDays;
        d.AvailabilityDate = c.AvailabilityDate;
        d.LinkedInUrl = c.LinkedInUrl;
        d.Source = c.Source;
        d.Educations = c.Educations.OrderByDescending(x => x.GraduationYear).Select(x => new CandidateEducationDto
        { Degree = x.Degree, University = x.University, Major = x.Major, GraduationYear = x.GraduationYear, Gpa = x.Gpa }).ToList();
        d.Experiences = c.Experiences.OrderByDescending(x => x.ToDate ?? DateTime.MaxValue).ThenByDescending(x => x.FromDate).Select(x => new CandidateExperienceDto
        { Company = x.Company, Position = x.Position, FromDate = x.FromDate, ToDate = x.ToDate, Responsibilities = x.Responsibilities, ReasonForLeaving = x.ReasonForLeaving }).ToList();
        d.Skills = c.Skills.OrderBy(x => x.Kind).ThenBy(x => x.Name).Select(x => new CandidateSkillDto
        { Kind = x.Kind, Name = x.Name, Level = x.Level, Issuer = x.Issuer, ExpiresOn = x.ExpiresOn }).ToList();
    }
}

public interface ICandidateRepo
{
    Task<ResponseDTO> GetList(int userId, CandidateFilterDto filter);
    Task<ResponseDTO> Get(int userId, int id);
    Task<ResponseDTO> Save(int userId, CandidateProfileDto model);
    Task<ResponseDTO> AddApplication(int userId, AddApplicationDto model);
    Task<CandidateDto> BuildDtoAsync(CandidateModel candidate, RecruitmentScope scope, bool includeApplications);
}

/// <summary>Talent pool for the recruitment team (CVs entered by HR, agencies, referrals, walk-ins...).</summary>
public class CandidateRepo : ICandidateRepo
{
    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;
    private readonly IRecruitmentFileService _files;

    public CandidateRepo(RecruitmentCore core, IRecruitmentFileService files)
    {
        _core = core;
        _db = core.Db;
        _files = files;
    }

    public async Task<ResponseDTO> GetList(int userId, CandidateFilterDto f)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team can see the candidates");

        var q = _db.Candidates.Where(c => !c.IsAnonymized);
        if (f.Source.HasValue) q = q.Where(c => c.Source == f.Source.Value);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            var sl = s.ToLowerInvariant();
            q = q.Where(c => c.FullName.Contains(s) || c.Email.Contains(sl) || (c.Mobile != null && c.Mobile.Contains(s))
                             || c.CandidateNumber.Contains(s) || (c.CurrentJobTitle != null && c.CurrentJobTitle.Contains(s)));
        }
        int total = await q.CountAsync();
        int size = Math.Clamp(f.PageSize, 1, 200);
        int page = Math.Max(f.PageIndex, 1);
        var rows = await q.OrderByDescending(c => c.Id).Skip((page - 1) * size).Take(size).ToListAsync();
        var ids = rows.Select(r => r.Id).ToList();
        var apps = await _db.JobApplications.Where(a => ids.Contains(a.CandidateId)).Select(a => a.CandidateId).ToListAsync();
        return ResponseDTO.SuccessPaginatedRes(rows.Select(c => ToListDto(c, apps.Count(a => a == c.Id))).ToList(), total, page, size);
    }

    public async Task<ResponseDTO> Get(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var c = await _db.Candidates.Include(x => x.Educations).Include(x => x.Experiences).Include(x => x.Skills).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return ResponseDTO.Error("Candidate not found");
        if (!scope.IsTeam && !await _core.VisibleApplications(scope).AnyAsync(a => a.CandidateId == id))
            return ResponseDTO.Error("Candidate not found");
        return ResponseDTO.Succeeded("Done", await BuildDtoAsync(c, scope, includeApplications: true));
    }

    public async Task<CandidateDto> BuildDtoAsync(CandidateModel c, RecruitmentScope scope, bool includeApplications)
    {
        if (c.Educations.Count == 0 && c.Experiences.Count == 0 && c.Skills.Count == 0 && c.Id > 0)
        {
            c.Educations = await _db.CandidateEducations.Where(x => x.CandidateId == c.Id).ToListAsync();
            c.Experiences = await _db.CandidateExperiences.Where(x => x.CandidateId == c.Id).ToListAsync();
            c.Skills = await _db.CandidateSkills.Where(x => x.CandidateId == c.Id).ToListAsync();
        }
        var d = new CandidateDto { CandidateNumber = c.CandidateNumber, ConsentAt = c.ConsentAt, CreatedAt = c.CreatedAt };
        CandidateProfile.ToDto(c, d);
        d.Files = await _files.ListAsync(RecruitmentEntity.Candidate, c.Id);
        d.HasCv = d.Files.Any(f => f.Category == RecruitmentFileCategory.Cv);
        if (includeApplications)
        {
            var apps = await _core.VisibleApplications(scope).Include(a => a.JobOpening).Where(a => a.CandidateId == c.Id)
                .OrderByDescending(a => a.AppliedAt).ToListAsync();
            foreach (var a in apps) a.Candidate = c;
            d.Applications = apps.Select(ApplicationRepo.ToListDto).ToList();
        }
        if (scope.IsTeam)
            d.PossibleDuplicates = await DuplicatesAsync(c.Email, c.Mobile, c.Id);
        return d;
    }

    public async Task<ResponseDTO> Save(int userId, CandidateProfileDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team can manage candidates");
        var errors = CandidateProfile.Validate(m);
        if (errors.Count > 0) return ResponseDTO.ErrorData("Invalid candidate", errors);

        var email = CandidateProfile.NormalizeEmail(m.Email);
        // BR-06: one profile per person (email = identity, also the portal login)
        var sameEmail = await _db.Candidates.FirstOrDefaultAsync(c => c.Email == email && c.Id != m.Id);
        if (sameEmail != null)
            return ResponseDTO.ErrorData($"A candidate with this email already exists ({sameEmail.CandidateNumber})", new { ExistingId = sameEmail.Id });

        CandidateModel? c;
        bool isNew = m.Id == 0;
        if (isNew)
        {
            c = new CandidateModel
            {
                CandidateNumber = await _core.NextNumberAsync("CAN", _core.TenantId),
                Source = m.Source == CandidateSource.CareersPortal ? CandidateSource.Manual : m.Source,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow,
                TenantId = _core.TenantId
            };
            _db.Candidates.Add(c);
        }
        else
        {
            c = await _db.Candidates.Include(x => x.Educations).Include(x => x.Experiences).Include(x => x.Skills).FirstOrDefaultAsync(x => x.Id == m.Id);
            if (c == null) return ResponseDTO.Error("Candidate not found");
            if (c.IsAnonymized) return ResponseDTO.Error("This candidate was anonymized");
            // a candidate who logs in to the portal owns his email: HR can not change it
            if (c.EmailVerifiedAt.HasValue && c.Email != email) return ResponseDTO.Error("The candidate verified this email on the portal: it can not be changed");
        }
        c.Email = email;
        CandidateProfile.Apply(_db, m, c);
        c.UpdatedBy = userId;

        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Candidate, c.Id, isNew ? "Created" : "Updated", userId);
        await _db.SaveChangesAsync();

        var duplicates = await DuplicatesAsync(c.Email, c.Mobile, c.Id);
        return ResponseDTO.Succeeded("Saved", new { c.Id, c.CandidateNumber, PossibleDuplicates = duplicates });
    }

    public async Task<ResponseDTO> AddApplication(int userId, AddApplicationDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team can add applications");
        var c = await _db.Candidates.FirstOrDefaultAsync(x => x.Id == m.CandidateId);
        if (c == null || c.IsAnonymized) return ResponseDTO.Error("Candidate not found");
        var o = await _db.JobOpenings.FirstOrDefaultAsync(x => x.Id == m.JobOpeningId);
        if (o == null) return ResponseDTO.Error("Job opening not found");
        if (!RecruitmentCore.CanManageOpening(scope, o)) return ResponseDTO.Error("You can not manage this job opening");
        if (o.Status is not (JobOpeningStatus.Published or JobOpeningStatus.OnHold or JobOpeningStatus.Approved))
            return ResponseDTO.Error("The job opening is not open");
        if (m.Source == CandidateSource.Referral && !m.ReferredByUserId.HasValue)
            return ResponseDTO.Error("Select the employee who referred the candidate");

        var (app, reactivated, error) = await ApplicationStages.CreateOrReactivateAsync(_db, _core, c, o, m.Source, null,
            m.ReferredByUserId, null, userId, null, ignoreFilters: false);
        if (app == null) return ResponseDTO.Error(error!);
        await _db.SaveChangesAsync();
        await _core.FlushPendingAuditsAsync();

        if (!string.IsNullOrWhiteSpace(m.Note))
        {
            _db.JobApplicationNotes.Add(new JobApplicationNoteModel
            {
                ApplicationId = app.Id, Text = RecruitmentCore.Trim(m.Note, 3000)!, Visibility = ApplicationNoteVisibility.RecruitmentTeam,
                CreatedBy = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }
        return ResponseDTO.Succeeded(reactivated ? "Application reactivated" : "Application added", new { app.Id, app.ApplicationNumber });
    }

    private async Task<List<CandidateListDto>> DuplicatesAsync(string email, string? mobile, int excludeId)
    {
        var local = email.Split('@')[0];
        var q = _db.Candidates.Where(c => c.Id != excludeId && !c.IsAnonymized
                                          && ((mobile != null && c.Mobile == mobile) || c.Email == email || (local.Length >= 4 && c.Email.StartsWith(local + "@"))));
        var rows = await q.Take(10).ToListAsync();
        return rows.Select(c => ToListDto(c, 0)).ToList();
    }

    private static CandidateListDto ToListDto(CandidateModel c, int apps) => new()
    {
        Id = c.Id,
        CandidateNumber = c.CandidateNumber,
        FullName = c.FullName,
        Email = c.Email,
        Mobile = c.Mobile,
        CurrentJobTitle = c.CurrentJobTitle,
        TotalExperienceYears = c.TotalExperienceYears,
        City = c.City,
        Source = c.Source,
        ApplicationsCount = apps,
        CreatedAt = c.CreatedAt
    };
}

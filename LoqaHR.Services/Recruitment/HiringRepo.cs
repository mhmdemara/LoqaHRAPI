using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Recruitment;

// =====================================================================================
//  ERP client (push mode). Replace / extend HttpErpClient when the ERP API contract is agreed.
// =====================================================================================

public sealed record ErpPushResult(bool Success, bool Transient, int? HttpStatus, string? EmployeeNumber, string? Error, int DurationMs);

public interface IErpClient
{
    Task<ErpPushResult> CreateEmployeeAsync(ErpEmployeeDto payload, ErpSettings erp, CancellationToken ct = default);
}

/// <summary>
/// POST {PushUrl} with the JSON payload, header Idempotency-Key (the ERP must return the same employee for
/// the same key) and the configured authentication header. Expected answer: {"employeeNumber": "..."}.
/// 409 + employeeNumber = already created (success). 408 / 429 / 5xx / timeout = retried later.
/// </summary>
public class HttpErpClient : IErpClient
{
    private readonly HttpClient _http;

    public HttpErpClient(HttpClient http) => _http = http;

    /// <summary>Sends one hire with the push settings of its company.</summary>
    public async Task<ErpPushResult> CreateEmployeeAsync(ErpEmployeeDto payload, ErpSettings erp, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, erp.PushUrl);
            req.Headers.TryAddWithoutValidation("Idempotency-Key", payload.IdempotencyKey);
            if (!string.IsNullOrWhiteSpace(erp.AuthHeaderName)) req.Headers.TryAddWithoutValidation(erp.AuthHeaderName, erp.AuthHeaderValue);
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(5, erp.TimeoutSeconds)));
            using var res = await _http.SendAsync(req, cts.Token);
            var body = await res.Content.ReadAsStringAsync(cts.Token);
            int code = (int)res.StatusCode;
            string? number = ReadEmployeeNumber(body);
            if ((res.IsSuccessStatusCode || res.StatusCode == HttpStatusCode.Conflict) && !string.IsNullOrWhiteSpace(number))
                return new ErpPushResult(true, false, code, number, null, (int)sw.ElapsedMilliseconds);
            bool transient = code == 408 || code == 429 || code >= 500;
            string err = res.IsSuccessStatusCode ? "The ERP did not return the employee number" : $"HTTP {code}: {ReadError(body)}";
            return new ErpPushResult(false, transient, code, null, err, (int)sw.ElapsedMilliseconds);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new ErpPushResult(false, true, null, null, ex is TaskCanceledException ? "Timeout" : ex.Message, (int)sw.ElapsedMilliseconds);
        }
    }

    private static string? ReadEmployeeNumber(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            foreach (var p in doc.RootElement.EnumerateObject())
                if (p.Name.Equals("employeeNumber", StringComparison.OrdinalIgnoreCase) || p.Name.Equals("employeeNo", StringComparison.OrdinalIgnoreCase))
                    return p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ToString();
        }
        catch (JsonException) { }
        return null;
    }

    private static string ReadError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            foreach (var p in doc.RootElement.EnumerateObject())
                if (p.Name.Equals("error", StringComparison.OrdinalIgnoreCase) || p.Name.Equals("message", StringComparison.OrdinalIgnoreCase))
                    return p.Value.ToString();
        }
        catch (JsonException) { }
        return body.Length > 300 ? body[..300] : body;
    }
}

// =====================================================================================
//  Hiring record (section 14, BR-12 / BR-13)
// =====================================================================================

public interface IHiringRepo
{
    Task<ResponseDTO> GetList(int userId, HiringFilterDto f);
    Task<ResponseDTO> ForApplication(int userId, int applicationId);
    Task<ResponseDTO> Save(int userId, SaveHiringDto m);
    Task<ResponseDTO> Submit(int userId, int id);
    Task<ResponseDTO> Retry(int userId, int id);
    Task<ResponseDTO> Cancel(int userId, int id, string? reason);
    Task<ResponseDTO> CompleteManually(int userId, int id, CompleteHiringDto m);
    // ERP (api key)
    Task<int?> TenantOfApiKeyAsync(string? apiKey);
    Task<List<ErpEmployeeDto>> PullAsync(int tenantId, int take);
    Task<ResponseDTO> AckAsync(int tenantId, string idempotencyKey, ErpAckDto ack);
}

public class HiringRepo : IHiringRepo
{
    public const string HirePrefix = "HIR";
    private static readonly int[] BackoffMinutes = { 1, 5, 15, 60, 240, 720 };

    private readonly RecruitmentCore _core;
    private readonly RecruitmentMessaging _msg;
    private readonly OnboardingRepo _onboarding;
    private readonly IErpClient? _erp;
    private readonly ITenantSettings _settings;
    private readonly ILogger<HiringRepo>? _logger;
    private AppDbContext _db => _core.Db;
    private ErpSettings Erp => _msg.Settings.Erp;

    public HiringRepo(RecruitmentCore core, RecruitmentMessaging msg, OnboardingRepo onboarding, ITenantSettings settings, IErpClient? erp = null, ILogger<HiringRepo>? logger = null)
    {
        _settings = settings;
        _core = core;
        _msg = msg;
        _onboarding = onboarding;
        _erp = erp;
        _logger = logger;
    }

    private string ModeName => Erp.Mode is "Pull" or "Push" or "Both" ? Erp.Mode : "None";

    // ------------------------------------------------------------------ read

    public async Task<ResponseDTO> GetList(int userId, HiringFilterDto f)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team sees the hiring records");
        var openings = _core.VisibleOpenings(scope).Select(o => o.Id);
        var q = _db.HiringRecords.Where(h => openings.Contains(h.JobOpeningId));
        if (f.Status.HasValue) q = q.Where(h => h.Status == f.Status.Value);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(h => h.FullName.Contains(s) || h.HireNumber.Contains(s) || (h.EmployeeNumber != null && h.EmployeeNumber.Contains(s)) || h.JobTitle.Contains(s));
        }
        int total = await q.CountAsync();
        var rows = await q.OrderBy(h => h.Status == HiringStatus.Failed ? 0 : h.Status == HiringStatus.Ready || h.Status == HiringStatus.Sent ? 1 : 2)
            .ThenByDescending(h => h.Id).Skip((Math.Max(f.PageIndex, 1) - 1) * f.PageSize).Take(f.PageSize).ToListAsync();
        var list = rows.Select(h => new HiringListDto
        {
            Id = h.Id, HireNumber = h.HireNumber, ApplicationId = h.ApplicationId, FullName = h.FullName, JobTitle = h.JobTitle, DepartmentCode = h.DepartmentCode,
            Status = h.Status, JoiningDate = h.JoiningDate, EmployeeNumber = h.EmployeeNumber, Attempts = h.Attempts, LastError = h.LastError,
            NextAttemptAt = h.NextAttemptAt, CompletedAt = h.CompletedAt, CreatedAt = h.CreatedAt
        }).ToList();
        return ResponseDTO.SuccessPaginatedRes(list, total, f.PageIndex, f.PageSize);
    }

    private async Task<(JobApplicationModel? a, RecruitmentScope scope, bool manage)> AppAsync(int userId, int applicationId)
    {
        var scope = await _core.ScopeAsync(userId);
        var a = await _core.VisibleApplications(scope).Include(x => x.JobOpening).Include(x => x.Candidate).FirstOrDefaultAsync(x => x.Id == applicationId);
        bool manage = a?.JobOpening != null && scope.IsTeam && RecruitmentCore.CanManageOpening(scope, a.JobOpening);
        return (a, scope, manage);
    }

    private async Task<(JobOfferModel? offer, JobOfferVersionModel? version)> AcceptedOfferAsync(int applicationId)
    {
        var o = await _db.JobOffers.IgnoreQueryFilters().Include(x => x.Versions)
            .Where(x => x.ApplicationId == applicationId && x.Status == OfferStatus.Accepted).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        var v = o?.Versions.Where(x => x.Status == OfferVersionStatus.Approved).OrderByDescending(x => x.VersionNo).FirstOrDefault();
        return (o, v);
    }

    public async Task<ResponseDTO> ForApplication(int userId, int applicationId)
    {
        var (a, scope, manage) = await AppAsync(userId, applicationId);
        if (a == null || !scope.IsTeam) return ResponseDTO.Error("Application not found");
        var h = await _db.HiringRecords.FirstOrDefaultAsync(x => x.ApplicationId == applicationId);
        var (offer, version) = await AcceptedOfferAsync(applicationId);
        if (h == null && (offer == null || version == null)) return ResponseDTO.Succeeded("Done", null);
        h ??= Proposal(a, offer!, version!);
        return ResponseDTO.Succeeded("Done", await ToDto(h, a, offer, manage, scope.IsHrAdmin));
    }

    /// <summary>Unsaved record prefilled from the approved offer and the candidate profile.</summary>
    private HiringRecordModel Proposal(JobApplicationModel a, JobOfferModel o, JobOfferVersionModel v)
    {
        var c = a.Candidate!;
        var req = a.JobOpening?.RequisitionId;
        return new HiringRecordModel
        {
            ApplicationId = a.Id, CandidateId = a.CandidateId, OfferId = o.Id, JobOpeningId = a.JobOpeningId, RequisitionId = req, Status = HiringStatus.Draft,
            FullName = c.FullName, Nationality = c.Nationality, Mobile = c.Mobile, Email = c.Email, DateOfBirth = c.DateOfBirth,
            BranchId = v.BranchId, DepartmentCode = v.DepartmentCode, JobTitle = v.JobTitle, Grade = v.Grade, ManagerId = v.ReportingManagerId,
            JoiningDate = v.JoiningDate ?? DateTime.UtcNow.Date, EmploymentType = v.EmploymentType, BasicSalary = v.BasicSalary, HousingAllowance = v.HousingAllowance,
            TransportationAllowance = v.TransportationAllowance, OtherAllowances = v.OtherAllowances, TenantId = a.TenantId
        };
    }

    /// <summary>Lines of the accepted offer version (from its fixed amounts when it has none).</summary>
    private async Task<List<RecruitmentSalaryLineModel>> OfferLinesAsync(JobOfferVersionModel v)
    {
        var lines = await RecruitmentSalary.OfVersionAsync(_db, v.Id);
        return lines.Count > 0 ? lines
            : await RecruitmentSalary.FromAmountsAsync(_db, v.TenantId, v.BasicSalary, v.HousingAllowance, v.TransportationAllowance, v.OtherAllowances);
    }

    /// <summary>Lines of a hiring record (from its fixed amounts when it has none).</summary>
    private async Task<List<RecruitmentSalaryLineModel>> HireLinesAsync(HiringRecordModel h)
    {
        if (h.Id == 0)
        {
            var (_, version) = await AcceptedOfferAsync(h.ApplicationId);
            if (version != null) return await OfferLinesAsync(version);
        }
        var lines = h.Id == 0 ? new List<RecruitmentSalaryLineModel>() : await RecruitmentSalary.OfHireAsync(_db, h.Id);
        return lines.Count > 0 ? lines
            : await RecruitmentSalary.FromAmountsAsync(_db, h.TenantId, h.BasicSalary, h.HousingAllowance, h.TransportationAllowance, h.OtherAllowances);
    }

    private async Task<HiringDto> ToDto(HiringRecordModel h, JobApplicationModel a, JobOfferModel? offer, bool manage, bool isHr)
    {
        var items = await _db.PreEmploymentItems.IgnoreQueryFilters().Where(i => i.ApplicationId == h.ApplicationId && i.TenantId == h.TenantId).ToListAsync();
        var names = await _core.UserNamesAsync(new[] { h.ManagerId });
        var branches = await _core.BranchNamesAsync(new[] { h.BranchId }, h.TenantId);
        var missing = await MissingAsync(h, items);
        var logs = h.Id == 0 ? new List<HiringSyncLogModel>() : await _db.HiringSyncLogs.Where(l => l.HiringRecordId == h.Id).OrderByDescending(l => l.Id).Take(50).ToListAsync();
        var plan = h.Id == 0 ? null : await _db.OnboardingPlans.Where(p => p.HiringRecordId == h.Id).Select(p => (int?)p.Id).FirstOrDefaultAsync();
        bool open = !ApplicationStages.IsClosed(a.Stage) || h.Status == HiringStatus.Completed;
        return new HiringDto
        {
            Id = h.Id, HireNumber = h.Id == 0 ? null : h.HireNumber, ApplicationId = h.ApplicationId, CandidateId = h.CandidateId, OfferId = h.OfferId,
            OfferNumber = offer?.OfferNumber, JobOpeningId = h.JobOpeningId, JobReference = a.JobOpening?.ReferenceNumber, Status = h.Status,
            FullName = h.FullName, NationalId = h.NationalId, Nationality = h.Nationality, Mobile = h.Mobile, Email = h.Email, DateOfBirth = h.DateOfBirth,
            BranchId = h.BranchId, BranchName = RecruitmentCore.Name(branches, h.BranchId), DepartmentCode = h.DepartmentCode, Section = h.Section,
            JobTitle = h.JobTitle, Grade = h.Grade, ManagerId = h.ManagerId, ManagerName = RecruitmentCore.Name(names, h.ManagerId), CostCenter = h.CostCenter,
            JoiningDate = h.JoiningDate, ActualJoiningDate = h.ActualJoiningDate, EmploymentType = h.EmploymentType, BasicSalary = h.BasicSalary,
            HousingAllowance = h.HousingAllowance, TransportationAllowance = h.TransportationAllowance, OtherAllowances = h.OtherAllowances,
            GrossSalary = Gross(h), ContractReference = h.ContractReference, EmployeeNumber = h.EmployeeNumber, Attempts = h.Attempts,
            LastAttemptAt = h.LastAttemptAt, NextAttemptAt = h.NextAttemptAt, LastError = h.LastError, SentAt = h.SentAt, CompletedAt = h.CompletedAt,
            CancelReason = h.CancelReason, IntegrationMode = ModeName, PreEmploymentComplete = PreEmploymentRepo.IsComplete(items), Missing = missing,
            Warnings = await WarningsAsync(h), OnboardingPlanId = plan, SalaryLines = RecruitmentSalary.ToDtos(await HireLinesAsync(h)),
            CanEdit = manage && open && h.Status is HiringStatus.Draft or HiringStatus.Failed,
            CanSubmit = manage && open && h.Status is HiringStatus.Draft && h.Id > 0 && missing.Count == 0,
            CanRetry = manage && h.Status == HiringStatus.Failed && missing.Count == 0,
            CanCancel = manage && h.Id > 0 && h.Status is HiringStatus.Draft or HiringStatus.Ready or HiringStatus.Failed,
            CanCompleteManually = manage && isHr && h.Status is HiringStatus.Ready or HiringStatus.Sent or HiringStatus.Failed,
            Logs = logs.Select(l => new HiringSyncLogDto { Direction = l.Direction, Success = l.Success, HttpStatus = l.HttpStatus, Message = l.Message, DurationMs = l.DurationMs, At = l.CreatedAt }).ToList(),
            History = h.Id == 0 ? new() : await _core.HistoryAsync(RecruitmentEntity.HiringRecord, h.Id)
        };
    }

    private static decimal Gross(HiringRecordModel h) => h.BasicSalary + h.HousingAllowance + h.TransportationAllowance + h.OtherAllowances;

    /// <summary>BR-12: what still blocks the employee creation.</summary>
    private async Task<List<string>> MissingAsync(HiringRecordModel h, List<PreEmploymentItemModel>? items = null)
    {
        items ??= await _db.PreEmploymentItems.IgnoreQueryFilters().Where(i => i.ApplicationId == h.ApplicationId && i.TenantId == h.TenantId).ToListAsync();
        var m = new List<string>();
        if (string.IsNullOrWhiteSpace(h.NationalId)) m.Add("National ID / Iqama number");
        if (string.IsNullOrWhiteSpace(h.FullName)) m.Add("Full name");
        if (string.IsNullOrWhiteSpace(h.DepartmentCode)) m.Add("Department");
        if (string.IsNullOrWhiteSpace(h.JobTitle)) m.Add("Job title");
        if (h.BasicSalary <= 0) m.Add("Basic salary");
        if (h.JoiningDate == default) m.Add("Joining date");
        if (items.Count == 0) m.Add("Pre-employment checklist not started");
        else m.AddRange(PreEmploymentRepo.MissingItems(items).Select(x => "Document / check: " + x));
        return m;
    }

    private async Task<List<string>> WarningsAsync(HiringRecordModel h)
    {
        var w = new List<string>();
        if (!string.IsNullOrWhiteSpace(h.Email) && await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.TenantId == h.TenantId && u.Email == h.Email))
            w.Add("An employee with the same e-mail already exists (re-hire?)");
        if (!string.IsNullOrWhiteSpace(h.Mobile) && await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.TenantId == h.TenantId && u.PhoneNumber == h.Mobile))
            w.Add("An employee with the same mobile already exists");
        return w;
    }

    // ------------------------------------------------------------------ HR actions

    public async Task<ResponseDTO> Save(int userId, SaveHiringDto m)
    {
        var (a, _, manage) = await AppAsync(userId, m.ApplicationId);
        if (a == null || !manage) return ResponseDTO.Error("You can not manage this application");
        if (a.Stage != ApplicationStage.OfferAccepted) return ResponseDTO.Error("The employee is created after the offer is accepted");
        var (offer, version) = await AcceptedOfferAsync(a.Id);
        if (offer == null || version == null) return ResponseDTO.Error("No accepted offer");

        var h = await _db.HiringRecords.FirstOrDefaultAsync(x => x.ApplicationId == a.Id);
        if (h != null && h.Status is not (HiringStatus.Draft or HiringStatus.Failed))
            return ResponseDTO.Error("The record is already sent: cancel it or wait for the ERP");
        var errors = new List<string>();
        if (m.NationalId != null && !System.Text.RegularExpressions.Regex.IsMatch(m.NationalId.Trim(), @"^[A-Za-z0-9-]{5,30}$")) errors.Add("The ID number is not valid");
        if (m.Email != null && m.Email.Trim().Length > 0 && !m.Email.Contains('@')) errors.Add("The e-mail is not valid");
        if (m.JoiningDate.HasValue && m.JoiningDate.Value.Date < DateTime.UtcNow.Date.AddDays(-60)) errors.Add("The joining date is not valid");
        if (errors.Count > 0) return ResponseDTO.ErrorData("Not saved", errors);

        bool isNew = h == null;
        if (h == null)
        {
            h = Proposal(a, offer, version);
            foreach (var l in await OfferLinesAsync(version)) { var c = RecruitmentSalary.Copy(l); c.HiringRecord = h; _db.RecruitmentSalaryLines.Add(c); }
            h.HireNumber = await _core.NextNumberAsync(HirePrefix, a.TenantId);
            h.IdempotencyKey = Guid.NewGuid().ToString("N");
            h.CreatedBy = userId;
            h.CreatedAt = DateTime.UtcNow;
            _db.HiringRecords.Add(h);
        }
        // salary, job and organisation come from the approved offer (not editable here)
        h.NationalId = RecruitmentCore.Trim(m.NationalId, 50);
        h.Nationality = RecruitmentCore.Trim(m.Nationality, 80) ?? h.Nationality;
        h.DateOfBirth = m.DateOfBirth?.Date ?? h.DateOfBirth;
        h.Mobile = RecruitmentCore.Trim(m.Mobile, 30) ?? h.Mobile;
        h.Email = RecruitmentCore.Trim(m.Email, 256) ?? h.Email;
        h.Section = RecruitmentCore.Trim(m.Section, 100);
        h.CostCenter = RecruitmentCore.Trim(m.CostCenter, 50);
        h.ManagerId = m.ManagerId ?? h.ManagerId;
        h.ContractReference = RecruitmentCore.Trim(m.ContractReference, 100);
        if (m.JoiningDate.HasValue) h.JoiningDate = m.JoiningDate.Value.Date;
        h.UpdatedBy = userId;
        h.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.HiringRecord, h.Id, isNew ? "Created" : "Updated", userId, to: h.Status.ToString(), tenantId: h.TenantId);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", h.Id);
    }

    private async Task<(HiringRecordModel? h, JobApplicationModel? a, ResponseDTO? err)> ManagedAsync(int userId, int id)
    {
        var h = await _db.HiringRecords.FirstOrDefaultAsync(x => x.Id == id);
        if (h == null) return (null, null, ResponseDTO.Error("Hiring record not found"));
        var (a, _, manage) = await AppAsync(userId, h.ApplicationId);
        if (a == null || !manage) return (null, null, ResponseDTO.Error("You can not manage this application"));
        return (h, a, null);
    }

    public async Task<ResponseDTO> Submit(int userId, int id)
    {
        var (h, a, err) = await ManagedAsync(userId, id);
        if (h == null) return err!;
        if (h.Status is not (HiringStatus.Draft or HiringStatus.Failed)) return ResponseDTO.Error("Already sent");
        var missing = await MissingAsync(h);
        if (missing.Count > 0) return ResponseDTO.ErrorData("BR-12: the employee can not be created before the mandatory requirements are complete", missing);
        // duplicate employee (same ID number on another hire of the company)
        var dup = await _db.HiringRecords.AnyAsync(x => x.Id != h.Id && x.NationalId == h.NationalId && x.Status != HiringStatus.Cancelled);
        if (dup) return ResponseDTO.Error("Another hiring record uses the same ID number: check for a duplicate employee");

        var from = h.Status;
        h.Status = HiringStatus.Ready;
        h.LastError = null;
        h.NextAttemptAt = Erp.PushEnabled ? DateTime.UtcNow : null;
        h.UpdatedBy = userId;
        h.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.HiringRecord, h.Id, "Submitted", userId, from.ToString(), "Ready", details: ModeName, tenantId: h.TenantId);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded(ModeName == "None" ? "Ready: enter the employee number when the employee is created" : "Ready for the ERP", new { h.Status });
    }

    public async Task<ResponseDTO> Retry(int userId, int id)
    {
        var (h, _, err) = await ManagedAsync(userId, id);
        if (h == null) return err!;
        if (h.Status != HiringStatus.Failed) return ResponseDTO.Error("Only a failed record can be retried");
        var missing = await MissingAsync(h);
        if (missing.Count > 0) return ResponseDTO.ErrorData("Complete the missing data first", missing);
        h.Status = HiringStatus.Ready;
        h.Attempts = 0;
        h.NextAttemptAt = Erp.PushEnabled ? DateTime.UtcNow : null;
        h.UpdatedBy = userId;
        h.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.HiringRecord, h.Id, "Retried", userId, "Failed", "Ready", tenantId: h.TenantId);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Queued again");
    }

    public async Task<ResponseDTO> Cancel(int userId, int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");   // BR-14
        var (h, _, err) = await ManagedAsync(userId, id);
        if (h == null) return err!;
        if (h.Status is HiringStatus.Sent or HiringStatus.Completed) return ResponseDTO.Error("The ERP is processing / created this employee: it can not be cancelled here");
        if (h.Status == HiringStatus.Cancelled) return ResponseDTO.Error("Already cancelled");
        var from = h.Status;
        h.Status = HiringStatus.Cancelled;
        h.CancelReason = RecruitmentCore.Trim(reason, 1000);
        h.NextAttemptAt = null;
        h.UpdatedBy = userId;
        h.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.HiringRecord, h.Id, "Cancelled", userId, from.ToString(), "Cancelled", reason, tenantId: h.TenantId);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Cancelled");
    }

    public async Task<ResponseDTO> CompleteManually(int userId, int id, CompleteHiringDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR confirms the employee number by hand");
        var (h, _, err) = await ManagedAsync(userId, id);
        if (h == null) return err!;
        if (h.Status is not (HiringStatus.Ready or HiringStatus.Sent or HiringStatus.Failed)) return ResponseDTO.Error("Send the record first");
        var number = RecruitmentCore.Trim(m.EmployeeNumber, 50);
        if (number == null) return ResponseDTO.Error("The employee number is required");
        if (await _db.HiringRecords.AnyAsync(x => x.Id != h.Id && x.EmployeeNumber == number)) return ResponseDTO.Error("This employee number is used by another hire");
        _db.HiringSyncLogs.Add(new HiringSyncLogModel { HiringRecordId = h.Id, Direction = ErpSyncDirection.Manual, Success = true, Message = "Entered by HR", TenantId = h.TenantId, CreatedBy = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        await CompleteAsync(h, number, userId);
        return ResponseDTO.Succeeded("Employee created", new { h.EmployeeNumber });
    }

    // ------------------------------------------------------------------ completion (BR-18 for the vacancy)

    private async Task CompleteAsync(HiringRecordModel h, string employeeNumber, int? userId)
    {
        var now = DateTime.UtcNow;
        var from = h.Status;
        h.Status = HiringStatus.Completed;
        h.EmployeeNumber = employeeNumber;
        h.CompletedAt = now;
        h.CompletedBy = userId;
        h.NextAttemptAt = null;
        h.LastError = null;
        h.UpdatedAt = now;
        var user = await _db.Users.IgnoreQueryFilters().Where(u => u.TenantId == h.TenantId && u.UniqueId == employeeNumber).Select(u => (int?)u.Id).FirstOrDefaultAsync();
        h.EmployeeUserId = user;
        if (user.HasValue && !string.IsNullOrWhiteSpace(h.Nationality))
        {
            // the Nitaqat report needs it: keep what the employee file does not have yet
            var emp = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == user.Value);
            if (emp != null && string.IsNullOrWhiteSpace(emp.Nationality))
                emp.Nationality = LoqaHR.Services.Reports.Nationalities.Normalize(h.Nationality);
        }
        _core.Audit(RecruitmentEntity.HiringRecord, h.Id, "Completed", userId, from.ToString(), "Completed", details: "Employee " + employeeNumber, tenantId: h.TenantId);

        var a = await _db.JobApplications.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == h.ApplicationId) ?? throw new InvalidOperationException("Application not found");
        _core.SetStage(a, ApplicationStage.Hired, userId, $"Employee {employeeNumber} ({h.HireNumber})");
        var c = await _db.Candidates.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == h.CandidateId);
        if (c != null && user.HasValue) c.EmployeeUserId = user;

        var o = await _db.JobOpenings.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == h.JobOpeningId) ?? throw new InvalidOperationException("Opening not found");
        o.HiredCount++;
        o.UpdatedAt = now;
        if (o.HiredCount >= o.Vacancies && o.Status is JobOpeningStatus.Published or JobOpeningStatus.OnHold or JobOpeningStatus.Approved)
        {
            var before = o.Status;
            o.Status = JobOpeningStatus.Closed;
            _core.Audit(RecruitmentEntity.JobOpening, o.Id, "Filled", userId, before.ToString(), "Closed", "All vacancies hired", tenantId: o.TenantId);
        }
        if (h.RequisitionId.HasValue)
        {
            var r = await _db.JobRequisitions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == h.RequisitionId.Value);
            if (r != null)
            {
                r.FilledCount++;
                if (r.FilledCount >= r.Vacancies && r.Status == RequisitionStatus.Approved)
                {
                    r.Status = RequisitionStatus.Filled;
                    _core.Audit(RecruitmentEntity.Requisition, r.Id, "Filled", userId, "Approved", "Filled", tenantId: r.TenantId);
                }
            }
        }
        await _db.SaveChangesAsync();

        int planId = await _onboarding.CreatePlanAsync(h);
        foreach (var uid in new[] { o.RecruiterId, o.HiringManagerId, h.CreatedBy }.Where(x => x.HasValue).Distinct())
            await _core.NotifyAsync(uid, $"{h.FullName} is now employee {employeeNumber}. Onboarding started.");
        if (c != null && !c.IsAnonymized)
        {
            var code = (await _db.Tenants.IgnoreQueryFilters().Where(t => t.Id == h.TenantId).Select(t => t.NormalizedName).FirstOrDefaultAsync() ?? "").ToLowerInvariant();
            var url = _msg.PortalUrl(code, "applications");
            await _msg.SendEventAsync(_db, h.TenantId, RecruitmentTemplates.WelcomeEmployee, c.Email, new MessageValues()
                .Set("CandidateName", c.FullName).Set("JobTitle", h.JobTitle).Set("EmployeeNumber", employeeNumber).Set("JoiningDate", h.JoiningDate.ToString("dd/MM/yyyy"))
                .Html("PortalButtonHtml", RecruitmentMessaging.Button(url, "My onboarding"), RecruitmentMessaging.Button(url, "الانضمام")));
        }
        _logger?.LogInformation("Hire {Hire} completed, employee {Employee}, onboarding plan {Plan}", h.HireNumber, employeeNumber, planId);
    }

    private async Task FailAsync(HiringRecordModel h, string error)
    {
        h.Status = HiringStatus.Failed;
        h.LastError = Sanitize(h, error);
        h.NextAttemptAt = null;
        h.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.HiringRecord, h.Id, "IntegrationFailed", null, "Sent", "Failed", h.LastError, tenantId: h.TenantId);
        await _db.SaveChangesAsync();
        var o = await _db.JobOpenings.IgnoreQueryFilters().Where(x => x.Id == h.JobOpeningId).Select(x => new { x.RecruiterId }).FirstOrDefaultAsync();
        var to = new[] { o?.RecruiterId, h.CreatedBy }.Where(x => x.HasValue).Distinct().ToList();
        var users = await _db.Users.IgnoreQueryFilters().Where(u => to.Contains(u.Id)).Select(u => new { u.Id, u.Email }).ToListAsync();
        var url = _msg.AppUrl($"recruitment/applications/{h.ApplicationId}?tab=hiring");
        foreach (var u in users)
        {
            await _core.NotifyAsync(u.Id, $"Employee creation failed: {h.FullName} ({h.HireNumber})");
            await _msg.SendEventAsync(_db, h.TenantId, RecruitmentTemplates.IntegrationFailed, u.Email, new MessageValues()
                .Set("EmployeeName", h.FullName).Set("HireNumber", h.HireNumber).Set("Error", h.LastError)
                .Html("ButtonHtml", RecruitmentMessaging.Button(url, "Open the hiring record"), RecruitmentMessaging.Button(url, "فتح سجل التعيين")));
        }
    }

    /// <summary>Logs never keep the ID number (section 14: no sensitive data in the logs).</summary>
    private static string? Sanitize(HiringRecordModel h, string? text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        if (!string.IsNullOrWhiteSpace(h.NationalId)) text = text.Replace(h.NationalId, "***");
        return text.Length > 1000 ? text[..1000] : text;
    }

    private void Log(HiringRecordModel h, ErpSyncDirection dir, bool ok, int? status, string? message, string? hash, int ms) =>
        _db.HiringSyncLogs.Add(new HiringSyncLogModel
        {
            HiringRecordId = h.Id, Direction = dir, Success = ok, HttpStatus = status, Message = Sanitize(h, message), PayloadHash = hash, DurationMs = ms,
            TenantId = h.TenantId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        });

    // ------------------------------------------------------------------ payload

    private async Task<ErpEmployeeDto> PayloadAsync(HiringRecordModel h)
    {
        var code = await _db.Tenants.IgnoreQueryFilters().Where(t => t.Id == h.TenantId).Select(t => t.NormalizedName).FirstOrDefaultAsync() ?? "";
        var branches = await _core.BranchNamesAsync(new[] { h.BranchId }, h.TenantId);
        var manager = h.ManagerId.HasValue ? await _db.Users.IgnoreQueryFilters().Where(u => u.Id == h.ManagerId).Select(u => u.UniqueId).FirstOrDefaultAsync() : null;
        return new ErpEmployeeDto
        {
            IdempotencyKey = h.IdempotencyKey, HireNumber = h.HireNumber, CompanyCode = code, CandidateId = h.CandidateId, ApplicationId = h.ApplicationId, OfferId = h.OfferId,
            FullName = h.FullName, NationalId = h.NationalId, Nationality = h.Nationality, DateOfBirth = h.DateOfBirth, Mobile = h.Mobile, Email = h.Email,
            BranchId = h.BranchId, BranchName = RecruitmentCore.Name(branches, h.BranchId), DepartmentCode = h.DepartmentCode, Section = h.Section, JobTitle = h.JobTitle,
            Grade = h.Grade, ManagerEmployeeNumber = manager, CostCenter = h.CostCenter, JoiningDate = h.JoiningDate, EmploymentType = h.EmploymentType.ToString(),
            BasicSalary = h.BasicSalary, HousingAllowance = h.HousingAllowance, TransportationAllowance = h.TransportationAllowance, OtherAllowances = h.OtherAllowances,
            GrossSalary = Gross(h), ContractReference = h.ContractReference, SalaryLines = RecruitmentSalary.ToErp(await HireLinesAsync(h))
        };
    }

    private static string Hash(ErpEmployeeDto p)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(p)));
        return Convert.ToHexString(bytes)[..32];
    }

    // ------------------------------------------------------------------ ERP: pull

    /// <summary>The company whose pull API key (setting RecruitmentErp.PullApiKey) is <paramref name="apiKey"/>, if it uses pull mode.</summary>
    public async Task<int?> TenantOfApiKeyAsync(string? apiKey)
    {
        var tenant = await _settings.TenantOfSecretAsync(TenantSettingsCatalog.Keys.HiresPullApiKey, apiKey);
        if (tenant == null) return null;
        return RecruitmentSettings.From(await _settings.ForAsync(tenant.Value)).Erp.PullEnabled ? tenant : null;
    }

    /// <summary>Ready hires (+ pulled ones not confirmed for 1 hour: delivered again with the same key).</summary>
    public async Task<List<ErpEmployeeDto>> PullAsync(int tenantId, int take)
    {
        var now = DateTime.UtcNow;
        var stale = now.AddHours(-1);
        var rows = await _db.HiringRecords.IgnoreQueryFilters()
            .Where(h => h.TenantId == tenantId && (h.Status == HiringStatus.Ready || (h.Status == HiringStatus.Sent && h.SentAt < stale)))
            .OrderBy(h => h.Id).Take(Math.Clamp(take, 1, 200)).ToListAsync();
        var list = new List<ErpEmployeeDto>();
        foreach (var h in rows)
        {
            var p = await PayloadAsync(h);
            list.Add(p);
            if (h.Status == HiringStatus.Ready) _core.Audit(RecruitmentEntity.HiringRecord, h.Id, "PulledByErp", null, "Ready", "Sent", tenantId: h.TenantId);
            h.Status = HiringStatus.Sent;
            h.SentAt = now;
            h.Attempts++;
            h.LastAttemptAt = now;
            h.UpdatedAt = now;
            Log(h, ErpSyncDirection.Pull, true, 200, "Read by the ERP", Hash(p), 0);
        }
        if (rows.Count > 0) await _db.SaveChangesAsync();
        return list;
    }

    /// <summary>ERP confirmation. Idempotent: the same key + same employee number answers OK again (BR-13).</summary>
    public async Task<ResponseDTO> AckAsync(int tenantId, string idempotencyKey, ErpAckDto ack)
    {
        var h = await _db.HiringRecords.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.IdempotencyKey == idempotencyKey);
        if (h == null) return ResponseDTO.Error("Unknown hire");
        var number = RecruitmentCore.Trim(ack.EmployeeNumber, 50);
        if (h.Status == HiringStatus.Completed)
        {
            if (ack.Success && number == h.EmployeeNumber) return ResponseDTO.Succeeded("Already confirmed", new { h.HireNumber, h.EmployeeNumber });
            return ResponseDTO.Error("This hire is already completed with another employee number");
        }
        if (h.Status == HiringStatus.Cancelled) return ResponseDTO.Error("This hire was cancelled in ESS: do not create the employee");
        if (h.Status is not (HiringStatus.Sent or HiringStatus.Ready or HiringStatus.Failed)) return ResponseDTO.Error("This hire is not waiting for the ERP");
        if (ack.Success)
        {
            if (number == null) return ResponseDTO.Error("employeeNumber is required");
            if (await _db.HiringRecords.IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId && x.Id != h.Id && x.EmployeeNumber == number))
                return ResponseDTO.Error("This employee number is already used by another hire");
            Log(h, ErpSyncDirection.Ack, true, 200, "Employee " + number, null, 0);
            await CompleteAsync(h, number, null);
            return ResponseDTO.Succeeded("Confirmed", new { h.HireNumber, h.EmployeeNumber });
        }
        Log(h, ErpSyncDirection.Ack, false, null, ack.Error ?? "Refused by the ERP", null, 0);
        await FailAsync(h, ack.Error ?? "Refused by the ERP");
        return ResponseDTO.Succeeded("Failure recorded");
    }

    // ------------------------------------------------------------------ ERP: push (background job)

    public async Task<int> PushDueAsync(DateTime now, CancellationToken ct = default)
    {
        if (_erp == null) return 0;
        // companies that push their hires (each company has its own ERP settings)
        var pushModes = await _db.ApplicationSettings.IgnoreQueryFilters().AsNoTracking()
            .Where(s => s.Key == TenantSettingsCatalog.Keys.HiresMode && (s.Value == "Push" || s.Value == "Both"))
            .Select(s => s.TenantId).Distinct().ToListAsync(ct);
        var tenants = new List<int>();
        foreach (var t in pushModes)
            if (RecruitmentSettings.From(await _settings.ForAsync(t)).Erp.PushEnabled) tenants.Add(t);
        if (tenants.Count == 0) return 0;

        var due = await _db.HiringRecords.IgnoreQueryFilters()
            .Where(h => tenants.Contains(h.TenantId) && h.Status == HiringStatus.Ready && (h.NextAttemptAt == null || h.NextAttemptAt <= now))
            .OrderBy(h => h.NextAttemptAt).Take(20).ToListAsync(ct);
        foreach (var h in due)
        {
            using var _ = _msg.ForTenant(h.TenantId);
            var p = await PayloadAsync(h);
            h.Status = HiringStatus.Sent;
            h.SentAt = now;
            h.Attempts++;
            h.LastAttemptAt = now;
            h.UpdatedAt = now;
            await _db.SaveChangesAsync(ct);

            var r = await _erp.CreateEmployeeAsync(p, Erp, ct);
            Log(h, ErpSyncDirection.Push, r.Success, r.HttpStatus, r.Success ? "Employee " + r.EmployeeNumber : r.Error, Hash(p), r.DurationMs);
            if (r.Success)
            {
                await CompleteAsync(h, r.EmployeeNumber!, null);
                continue;
            }
            if (r.Transient && h.Attempts < Math.Max(1, Erp.MaxAttempts))
            {
                h.Status = HiringStatus.Ready;
                h.LastError = Sanitize(h, r.Error);
                h.NextAttemptAt = now.AddMinutes(BackoffMinutes[Math.Min(h.Attempts - 1, BackoffMinutes.Length - 1)]);
                await _db.SaveChangesAsync(ct);
            }
            else
            {
                await FailAsync(h, (r.Transient ? $"Stopped after {h.Attempts} attempts. " : "") + r.Error);
            }
        }
        return due.Count;
    }
}

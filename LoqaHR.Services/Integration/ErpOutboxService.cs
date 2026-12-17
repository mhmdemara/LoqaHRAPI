using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Integration;
using LoqaHR.Dtos.Workflow;
using LoqaHR.ERPIntegration.Interfaces;
using LoqaHR.ERPIntegration.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Integration
{
    public interface IErpOutboxService
    {
        /// <summary>Sends the records of the current company that are due. Returns (sent, failed, retried later).</summary>
        Task<ErpOutboxRunResult> ProcessDueAsync(int maxRecords = 50, CancellationToken ct = default);

        Task<ResponseDTO> GetAll(ErpOutboxFilter filter);
        Task<ResponseDTO> Summary();
        Task<ResponseDTO> Retry(int id);
        Task<ResponseDTO> Skip(int id);

        /// <summary>Queues an approved record by hand (e.g. approved before the outbox existed).</summary>
        Task<ResponseDTO> Enqueue(string targetEntity, int entityId);
    }

    public class ErpOutboxRunResult
    {
        public int Sent { get; set; }
        public int Failed { get; set; }
        public int Retrying { get; set; }
    }

    public class ErpOutboxFilter
    {
        public ErpOutboxStatus? Status { get; set; }
        public string? TargetEntity { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    public class ErpOutboxRowDto
    {
        public int Id { get; set; }
        public string TargetEntity { get; set; } = "";
        public int EntityId { get; set; }
        public ErpOutboxStatus Status { get; set; }
        public int Attempts { get; set; }
        public DateTime NextAttemptAt { get; set; }
        public DateTime? SentAt { get; set; }
        public string? LastError { get; set; }
        public string? ErpReference { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Sends queued records to D365 one by one (so one bad record never blocks the others).
    /// Data errors (missing ERP code, unknown employee) stop at once with a clear message;
    /// connection / D365 errors are retried with a growing delay (5 min, 10, 20 … up to 6 h, 8 tries).
    /// The payload uses the exact D365 data member names, and every D365 operation ignores a request id
    /// it already has, so sending a record twice is harmless.
    /// </summary>
    public class ErpOutboxService : IErpOutboxService
    {
        public const int MaxAttempts = 8;

        private readonly AppDbContext _db;
        private readonly IERPSrvs _erp;
        private readonly ILogger<ErpOutboxService> _log;

        public ErpOutboxService(AppDbContext db, IERPSrvs erp, ILogger<ErpOutboxService> log)
        {
            _db = db;
            _erp = erp;
            _log = log;
        }

        // ------------------------------------------------------------------ run

        public async Task<ErpOutboxRunResult> ProcessDueAsync(int maxRecords = 50, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var rows = await _db.ErpOutbox
                .Where(x => x.Status == ErpOutboxStatus.Pending && x.NextAttemptAt <= now)
                .OrderBy(x => x.Id)
                .Take(maxRecords)
                .ToListAsync(ct);

            var result = new ErpOutboxRunResult();
            foreach (var row in rows)
            {
                if (ct.IsCancellationRequested) break;
                SendOutcome outcome;
                try
                {
                    outcome = await SendAsync(row);
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, "ERP outbox {Entity} {Id} failed", row.TargetEntity, row.EntityId);
                    outcome = SendOutcome.Retry(ex.Message);
                }

                row.Attempts++;
                if (outcome.Payload != null) row.LastPayload = outcome.Payload;
                if (outcome.Success)
                {
                    row.Status = ErpOutboxStatus.Sent;
                    row.SentAt = DateTime.UtcNow;
                    row.LastError = null;
                    row.ErpReference = Cut(outcome.Message, 500);
                    result.Sent++;
                }
                else if (outcome.DataError || row.Attempts >= MaxAttempts)
                {
                    row.Status = ErpOutboxStatus.Failed;
                    row.LastError = Cut(outcome.Message, 2000);
                    result.Failed++;
                }
                else
                {
                    row.LastError = Cut(outcome.Message, 2000);
                    row.NextAttemptAt = DateTime.UtcNow.AddMinutes(Math.Min(5 * Math.Pow(2, row.Attempts - 1), 360));
                    result.Retrying++;
                }
                await _db.SaveChangesAsync(ct);
            }
            return result;
        }

        private sealed class SendOutcome
        {
            public bool Success { get; init; }
            public bool DataError { get; init; }
            public string Message { get; init; } = "";
            public string? Payload { get; set; }

            public static SendOutcome Ok(string message) => new() { Success = true, Message = message };
            public static SendOutcome Invalid(string message) => new() { DataError = true, Message = message };
            public static SendOutcome Retry(string message) => new() { Message = message };
        }

        private Task<SendOutcome> SendAsync(ErpOutboxModel row) => row.TargetEntity switch
        {
            WorkFlowTypeName.LeaveRequests => SendLeave(row.EntityId),
            WorkFlowTypeName.LoanRequests => SendLoan(row.EntityId),
            WorkFlowTypeName.ResignationRequests => SendResignation(row.EntityId),
            WorkFlowTypeName.BankInstallationRequests => SendBankInstallation(row.EntityId),
            WorkFlowTypeName.ClearanceRequests => SendClearance(row.EntityId),
            WorkFlowTypeName.TravelRequests => SendTravel(row.EntityId),
            ErpOutboxQueue.Assets => SendAsset(row.EntityId),
            _ => Task.FromResult(SendOutcome.Invalid($"{row.TargetEntity} is not sent to D365")),
        };

        // ------------------------------------------------------------------ senders (exact D365 DataMember names)

        private async Task<SendOutcome> SendLeave(int id)
        {
            var r = await _db.LeaveRequests!.Include(x => x.LeaveType).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return SendOutcome.Invalid("Leave request not found");
            if (r.Status != RequestStatus.Approved) return SendOutcome.Invalid("The leave request is not approved");
            if (string.IsNullOrWhiteSpace(r.LeaveType?.ERPCode)) return SendOutcome.Invalid($"Leave type \"{r.LeaveType?.Name}\" has no ERP code");
            if (string.IsNullOrWhiteSpace(r.User?.UniqueId)) return SendOutcome.Invalid("The employee has no employee code");

            var outcome = await Post(ERPURLModel.CreateVacation, "RecData", new
            {
                RequestID = r.Id,
                CompanyCodeID = _erp.CompanyCode,
                WorkerCodeId = r.User.UniqueId,
                VacationTypeId = r.LeaveType!.ERPCode,
                RequestDate = D(r.CreatedAt),
                FromDate = D(r.FromDate),
                ToDate = D(r.ToDate),
                Notes = r.Comments ?? "",
            });
            if (outcome.Success) r.IsIntegrated = true;
            return outcome;
        }

        private async Task<SendOutcome> SendLoan(int id)
        {
            var r = await _db.LoanRequests!.Include(x => x.LoanType).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return SendOutcome.Invalid("Loan request not found");
            if (r.Status != RequestStatus.Approved) return SendOutcome.Invalid("The loan request is not approved");
            if (string.IsNullOrWhiteSpace(r.LoanType?.ERPCode)) return SendOutcome.Invalid($"Loan type \"{r.LoanType?.Name}\" has no ERP code");
            if (string.IsNullOrWhiteSpace(r.User?.UniqueId)) return SendOutcome.Invalid("The employee has no employee code");

            return await Post(ERPURLModel.CreateLoanRequest, "RecData", new
            {
                RequestID = r.Id,
                CompanyCodeID = _erp.CompanyCode,
                WorkerCodeId = r.User.UniqueId,
                LoanType = r.LoanType!.ERPCode,
                FromDate = D(r.TransDate),
                LoanValue = r.Amount,
                MonthlyPayment = r.DeductedAmount,
                Notes = r.Comments ?? "",
            });
        }

        private async Task<SendOutcome> SendResignation(int id)
        {
            var r = await _db.ResignationRequest!.Include(x => x.ResignationType).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return SendOutcome.Invalid("Resignation request not found");
            if (r.Status != RequestStatus.Approved) return SendOutcome.Invalid("The resignation request is not approved");
            if (string.IsNullOrWhiteSpace(r.ResignationType?.ERPCode)) return SendOutcome.Invalid($"Resignation type \"{r.ResignationType?.Name}\" has no ERP code (end-of-service type)");
            if (string.IsNullOrWhiteSpace(r.User?.UniqueId)) return SendOutcome.Invalid("The employee has no employee code");

            // D365 CreateEOSRequest: RequestDate becomes the last working day of the EOS request
            return await Post(ERPURLModel.CreateEOSRequest, "RecData", new
            {
                SelfServiceID = r.Id,
                CompanyCodeID = _erp.CompanyCode,
                WorkerCodeId = r.User.UniqueId,
                EOSType = r.ResignationType!.ERPCode,
                RequestDate = D(r.LastWorkingDate),
                RequestedLastWorkingDate = D(r.LastWorkingDate),
            });
        }

        private async Task<SendOutcome> SendBankInstallation(int id)
        {
            var r = await _db.BankInstallation!.Include(x => x.WorkerBank).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return SendOutcome.Invalid("Bank installation request not found");
            if (r.WorkflowState != WorkflowState.Approved) return SendOutcome.Invalid("The bank installation request is not approved");
            if (string.IsNullOrWhiteSpace(r.WorkerBank?.BankCodeID)) return SendOutcome.Invalid("The employee bank has no bank code");

            var outcome = await Post(ERPURLModel.CreateBankInstallation, "RecData", new
            {
                RequestID = r.Id,
                CompanyCodeID = _erp.CompanyCode,
                UserId = r.UserId,
                BankId = r.WorkerBank!.BankCodeID,
                TransDate = D(r.RequestDate),
                ToWhom = r.Notes ?? "",
            });
            if (outcome.Success) r.IsIntegrated = true;
            return outcome;
        }

        private async Task<SendOutcome> SendClearance(int id)
        {
            var r = await _db.MZYClearance!.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return SendOutcome.Invalid("Clearance request not found");
            if (r.WorkflowState != WorkflowState.Approved) return SendOutcome.Invalid("The clearance request is not approved");

            var outcome = await Post(ERPURLModel.CreateClearanceRequest, "RecData", new
            {
                SelfServiceID = r.Id,
                CompanyCodeID = _erp.CompanyCode,
                UserId = r.UserId,
                WorkerCodeId = r.User?.UniqueId ?? "",
                EOSRequestCodeId = r.EOSTransCodeId ?? "",
                TransDate = D(r.TransDate),
            });
            if (outcome.Success) r.IsIntegrated = true;
            return outcome;
        }

        private async Task<SendOutcome> SendTravel(int id)
        {
            var r = await _db.TravelRequest!.Include(x => x.TravelTo).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return SendOutcome.Invalid("Travel request not found");
            if (r.Status != RequestStatus.Approved) return SendOutcome.Invalid("The travel request is not approved");
            if (string.IsNullOrWhiteSpace(r.TravelTo?.TravelToERPCode)) return SendOutcome.Invalid($"Travel destination \"{r.TravelTo?.TravelTo}\" has no ERP code");

            var outcome = await Post(ERPURLModel.CreateBusinessTrip, "RecData", new
            {
                RequestID = r.Id,
                CompanyCodeID = _erp.CompanyCode,
                UserId = r.UserId,
                BusinessTripPlace = r.TravelTo!.TravelToERPCode,
                FromDate = D(r.TravelDate),
                ToDate = D(r.TravelToDate),
                Note = r.Comments ?? "",
            });
            if (outcome.Success) r.IsIntegrated = true;
            return outcome;
        }

        /// <summary>
        /// Sends the current values of an edited asset (same D365 operation and members as before). Clears the
        /// asset's NeedsErpUpdate flag when D365 accepts them, unless the asset was edited again meanwhile.
        /// </summary>
        private async Task<SendOutcome> SendAsset(int id)
        {
            var r = await _db.AssetModel.FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return SendOutcome.Invalid("Asset not found");
            if (!r.NeedsErpUpdate) return SendOutcome.Ok("Nothing to send: D365 already has the values");
            var editedAt = r.ValuesUpdatedAt;

            var outcome = await Post(ERPURLModel.UpdateAsset, "_request", new
            {
                RequestID = r.LastChangeRequestId ?? r.Id,
                CompanyCodeID = _erp.CompanyCode,
                AssetId = r.AssetId,
                Name = r.AssetName ?? "",
                Location = r.Location ?? "",
                RoomNumber = r.RoomNumber ?? "",
                Barcode = r.Barcode ?? "",
                SerialNum = r.SerialNum ?? "",
                Make = r.Make ?? "",
                Model = r.Model ?? "",
                ModelYear = r.ModelYear ?? "",
                ResponsibleWorkerCode = r.WorkerCode ?? "",
                MajorType = r.Classification ?? "",
                Priority = (int)r.Priority,
                ExpectedDeliveryDate = D(r.ExpectedDeliveryDate),
            });
            if (outcome.Success)
            {
                r.ErpUpdatedAt = DateTime.UtcNow;
                // edited again while sending: keep the flag, the edit queued the asset again
                var latest = await _db.AssetModel.AsNoTracking().Where(x => x.Id == id).Select(x => x.ValuesUpdatedAt).FirstOrDefaultAsync();
                if (latest == editedAt) r.NeedsErpUpdate = false;
                else return new SendOutcome { Message = "Sent, but the asset was edited again meanwhile: the new values are sent next", Payload = outcome.Payload };
            }
            return outcome;
        }

        /// <summary>D365 date member: date only; an empty date is D365's empty date 1900-01-01.</summary>
        private static string D(DateTime? value) => (value ?? new DateTime(1900, 1, 1)).ToString("yyyy-MM-dd'T'00:00:00");

        private async Task<SendOutcome> Post(string operation, string parameter, object record)
        {
            ErpOperationResult res = await _erp.PostRecords(operation, parameter, new[] { record });
            var message = res.Describe();
            SendOutcome outcome;
            if (res.IsSuccess && !LooksLikeNotFound(res))
                outcome = SendOutcome.Ok(string.IsNullOrWhiteSpace(message) ? "Done" : message);
            else if (res.IsTransportError)
                outcome = SendOutcome.Retry(message);
            else if (LooksLikeNotFound(res))
                outcome = SendOutcome.Invalid(message);          // e.g. employee not in D365: retrying will not help
            else
                outcome = SendOutcome.Retry(message);            // D365 refused (validation / locked period): retried, then Failed
            outcome.Payload = res.Payload;
            return outcome;
        }

        /// <summary>The older D365 operations report a missing employee as a warning with IsPassed = true.</summary>
        private static bool LooksLikeNotFound(ErpOperationResult res) =>
            res.Warnings.Concat(res.Errors).Any(w =>
                w.Contains("Cannot found", StringComparison.OrdinalIgnoreCase) ||
                w.Contains("does not exist", StringComparison.OrdinalIgnoreCase) ||
                w.Contains("غير موجود", StringComparison.Ordinal));

        private static string? Cut(string? s, int max) => s == null ? null : (s.Length <= max ? s : s.Substring(0, max));

        // ------------------------------------------------------------------ admin

        public async Task<ResponseDTO> GetAll(ErpOutboxFilter filter)
        {
            filter ??= new ErpOutboxFilter();
            var q = _db.ErpOutbox.AsNoTracking().AsQueryable();
            if (filter.Status.HasValue) q = q.Where(x => x.Status == filter.Status);
            if (!string.IsNullOrWhiteSpace(filter.TargetEntity)) q = q.Where(x => x.TargetEntity == filter.TargetEntity);
            var total = await q.CountAsync();
            int size = filter.PageSize is > 0 and <= 500 ? filter.PageSize : 50;
            int page = filter.PageIndex > 0 ? filter.PageIndex : 1;
            var rows = await q.OrderByDescending(x => x.Id).Skip((page - 1) * size).Take(size)
                .Select(x => new ErpOutboxRowDto
                {
                    Id = x.Id,
                    TargetEntity = x.TargetEntity,
                    EntityId = x.EntityId,
                    Status = x.Status,
                    Attempts = x.Attempts,
                    NextAttemptAt = x.NextAttemptAt,
                    SentAt = x.SentAt,
                    LastError = x.LastError,
                    ErpReference = x.ErpReference,
                    CreatedAt = x.CreatedAt,
                }).ToListAsync();
            return ResponseDTO.SuccessPaginatedRes(rows, total, page, size);
        }

        public async Task<ResponseDTO> Summary()
        {
            var counts = await _db.ErpOutbox.AsNoTracking()
                .GroupBy(x => new { x.TargetEntity, x.Status })
                .Select(g => new { g.Key.TargetEntity, g.Key.Status, Count = g.Count() })
                .ToListAsync();
            return ResponseDTO.Succeeded(_data: counts);
        }

        public async Task<ResponseDTO> Retry(int id)
        {
            var row = await _db.ErpOutbox.FirstOrDefaultAsync(x => x.Id == id);
            if (row == null) return ResponseDTO.Error("Record not found");
            if (row.Status == ErpOutboxStatus.Sent) return ResponseDTO.Error("Already sent");
            row.Status = ErpOutboxStatus.Pending;
            row.Attempts = 0;
            row.NextAttemptAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Queued");
        }

        public async Task<ResponseDTO> Skip(int id)
        {
            var row = await _db.ErpOutbox.FirstOrDefaultAsync(x => x.Id == id);
            if (row == null) return ResponseDTO.Error("Record not found");
            if (row.Status == ErpOutboxStatus.Sent) return ResponseDTO.Error("Already sent");
            row.Status = ErpOutboxStatus.Skipped;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Skipped");
        }

        public async Task<ResponseDTO> Enqueue(string targetEntity, int entityId)
        {
            var entry = LoqaHR.Services.Workflow.WorkflowEntityRegistry.Find(targetEntity);
            if (entry == null || !ErpOutboxQueue.IsSupported(entry.Name)) return ResponseDTO.Error("This request type is not sent to D365");
            if (await _db.FindAsync(entry.ModelType, entityId) is not LoqaHR.Access.Models.Base.BaseTenant entity)
                return ResponseDTO.Error("Request not found");
            await ErpOutboxQueue.EnqueueAsync(_db, entry.Name, entityId, entity.TenantId);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Queued");
        }
    }
}

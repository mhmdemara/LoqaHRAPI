using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Employee;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Recruitment;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Services.Settings;

namespace LoqaHR.Services.Employee
{
    /// <summary>
    /// Employee documents (number, dates, scanned copy, expiry state) and employment contracts
    /// (limited / unlimited, renewals). HR manages them; an employee sees his own.
    /// A contract with probation days starts the employee's probation (first contract only).
    /// Files go to the shared secure file store (RecruitmentFiles, entity EmployeeDocument / EmployeeContract).
    /// </summary>
    public interface IEmployeeRecordsService
    {
        Task<ResponseDTO> GetDocuments(int? userId, int? typeId, DocumentState? state, string? search);
        Task<ResponseDTO> GetMyDocuments(int userId);
        Task<ResponseDTO> GetMissingDocuments();
        Task<ResponseDTO> GetDocumentsSummary();
        Task<ResponseDTO> SaveDocument(SaveEmployeeDocument dto, int currentUserId);
        Task<ResponseDTO> DeleteDocument(int id);

        Task<ResponseDTO> GetContracts(int? userId, ContractStatus? status, int? endingWithinDays, string? search);
        Task<ResponseDTO> GetMyContracts(int userId);
        Task<ResponseDTO> SaveContract(SaveEmployeeContract dto, int currentUserId);
        Task<ResponseDTO> RenewContract(RenewEmployeeContract dto, int currentUserId);
        Task<ResponseDTO> EndContract(EndEmployeeContract dto, int currentUserId);
        Task<ResponseDTO> DeleteContract(int id);

        /// <summary>Attaches (replaces) the scanned copy of a document or contract.</summary>
        Task<ResponseDTO> UploadFile(RecruitmentEntity entity, int id, Stream content, string fileName, long length, int currentUserId);

        /// <summary>HR, or the employee the file belongs to.</summary>
        Task<(RecruitmentFileModel File, Stream Content)?> Download(int fileId, int currentUserId, bool isHr);
    }

    public class EmployeeRecordsService : IEmployeeRecordsService
    {
        private const string Ok = "Done";
        private readonly AppDbContext _db;
        private readonly IRecruitmentFileService _files;
        private readonly ITenantSettings _settings;

        public EmployeeRecordsService(AppDbContext db, IRecruitmentFileService files, ITenantSettings settings)
        {
            _db = db;
            _files = files;
            _settings = settings;
        }

        private int MaxProbationDays => _settings.Current.Int(TenantSettingsCatalog.Keys.MaxProbationDays);

        // ================================================================== documents

        public async Task<ResponseDTO> GetDocuments(int? userId, int? typeId, DocumentState? state, string? search)
        {
            var q = _db.EmployeeDocuments.AsNoTracking().Include(d => d.DocumentType).AsQueryable();
            if (userId.HasValue) q = q.Where(d => d.UserId == userId);
            if (typeId.HasValue) q = q.Where(d => d.DocumentTypeId == typeId);
            var today = DateTime.Now.Date;
            if (state == DocumentState.Expired) q = q.Where(d => d.ExpiryDate != null && d.ExpiryDate < today);
            else if (state == DocumentState.ExpiringSoon)
                q = q.Where(d => d.ExpiryDate != null && d.ExpiryDate >= today && d.ExpiryDate <= today.AddDays(d.DocumentType!.AlertDaysBefore));
            else if (state == DocumentState.Valid)
                q = q.Where(d => d.ExpiryDate != null && d.ExpiryDate > today.AddDays(d.DocumentType!.AlertDaysBefore));
            else if (state == DocumentState.NoExpiry) q = q.Where(d => d.ExpiryDate == null);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                var ids = _db.Users.Where(u => (u.FirstName + " " + u.LastName).Contains(s) || (u.UniqueId != null && u.UniqueId.Contains(s))).Select(u => u.Id);
                q = q.Where(d => ids.Contains(d.UserId) || (d.Number != null && d.Number.Contains(s)));
            }
            var rows = await q.OrderBy(d => d.ExpiryDate == null).ThenBy(d => d.ExpiryDate).Take(3000).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToDocumentDtos(rows));
        }

        public async Task<ResponseDTO> GetMyDocuments(int userId)
        {
            var rows = await _db.EmployeeDocuments.AsNoTracking().Include(d => d.DocumentType)
                .Where(d => d.UserId == userId).OrderBy(d => d.DocumentType!.Name).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToDocumentDtos(rows));
        }

        public async Task<ResponseDTO> GetMissingDocuments()
        {
            return ResponseDTO.Succeeded(Ok, await MissingAsync());
        }

        public async Task<ResponseDTO> GetDocumentsSummary()
        {
            var today = DateTime.Now.Date;
            var docs = await _db.EmployeeDocuments.AsNoTracking()
                .Select(d => new { d.ExpiryDate, d.DocumentType!.AlertDaysBefore }).ToListAsync();
            return ResponseDTO.Succeeded(Ok, new DocumentsSummaryDto
            {
                Total = docs.Count,
                Expired = docs.Count(d => d.ExpiryDate < today),
                ExpiringSoon = docs.Count(d => d.ExpiryDate >= today && d.ExpiryDate <= today.AddDays(d.AlertDaysBefore)),
                EmployeesMissingMandatory = (await MissingAsync()).Count,
            });
        }

        private async Task<List<MissingDocumentDto>> MissingAsync()
        {
            var mandatory = await _db.EmployeeDocumentTypes.AsNoTracking().Where(t => t.IsActive && t.IsMandatory)
                .Select(t => new { t.Id, t.Name }).ToListAsync();
            if (mandatory.Count == 0) return new List<MissingDocumentDto>();
            var typeIds = mandatory.Select(t => t.Id).ToList();
            var have = await _db.EmployeeDocuments.AsNoTracking().Where(d => typeIds.Contains(d.DocumentTypeId))
                .Select(d => new { d.UserId, d.DocumentTypeId }).Distinct().ToListAsync();
            var haveSet = have.Select(h => (h.UserId, h.DocumentTypeId)).ToHashSet();
            var people = await _db.Users.AsNoTracking().Where(u => u.Status == UserStatus.Active)
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName, u.DepartmentCode })
                .ToListAsync();
            return people
                .Select(p => new MissingDocumentDto
                {
                    UserId = p.Id,
                    WorkerCode = p.UniqueId,
                    WorkerName = p.Name.Trim(),
                    DepartmentCode = p.DepartmentCode,
                    Missing = mandatory.Where(t => !haveSet.Contains((p.Id, t.Id))).Select(t => t.Name).ToList(),
                })
                .Where(m => m.Missing.Count > 0)
                .OrderBy(m => m.WorkerName)
                .ToList();
        }

        public async Task<ResponseDTO> SaveDocument(SaveEmployeeDocument dto, int currentUserId)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var errors = new List<string>();
            var type = await _db.EmployeeDocumentTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == dto.DocumentTypeId);
            var issue = ParseOptionalDate(dto.IssueDate, "Issue date", errors);
            var expiry = ParseOptionalDate(dto.ExpiryDate, "Expiry date", errors);
            var number = (dto.Number ?? "").Trim();
            var place = (dto.IssuePlace ?? "").Trim();
            var notes = (dto.Notes ?? "").Trim();

            if (type == null) errors.Add("Document type not found");
            else if (!type.IsActive && dto.Id == null) errors.Add("The document type is inactive");
            if (!await _db.Users.AnyAsync(u => u.Id == dto.UserId)) errors.Add("Employee not found");
            if (number.Length > 50) errors.Add("Number can't be longer than 50 characters");
            if (place.Length > 100) errors.Add("Issue place can't be longer than 100 characters");
            if (notes.Length > 300) errors.Add("Notes can't be longer than 300 characters");
            if (type?.RequiresExpiry == true && expiry == null && !errors.Any(e => e.StartsWith("Expiry"))) errors.Add("Expiry date is required for this document type");
            if (issue.HasValue && issue > DateTime.Now.Date) errors.Add("The issue date can't be in the future");
            if (issue.HasValue && expiry.HasValue && expiry <= issue) errors.Add("The expiry date must be after the issue date");
            if (errors.Count > 0) return Fail(errors);

            // the same document (type + number) once per employee
            if (number.Length > 0 && await _db.EmployeeDocuments.AnyAsync(d => d.Id != (dto.Id ?? 0) && d.UserId == dto.UserId
                                                                              && d.DocumentTypeId == dto.DocumentTypeId && d.Number == number))
                return ResponseDTO.Error("This document is already recorded for the employee");

            EmployeeDocumentModel entity;
            if (dto.Id is > 0)
            {
                var found = await _db.EmployeeDocuments.FirstOrDefaultAsync(d => d.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Document not found");
                if (found.UserId != dto.UserId) return ResponseDTO.Error("The employee of a document can't change");
                entity = found;
                entity.UpdatedBy = currentUserId;
                if (entity.ExpiryDate != expiry)
                {
                    // a renewed document alerts again for its new date
                    entity.ExpiryAlertSentFor = null;
                    entity.ExpiredAlertSent = false;
                }
            }
            else
            {
                entity = new EmployeeDocumentModel { UserId = dto.UserId, CreatedBy = currentUserId, UpdatedBy = currentUserId };
                _db.EmployeeDocuments.Add(entity);
            }
            entity.DocumentTypeId = dto.DocumentTypeId;
            entity.Number = number.Length == 0 ? null : number;
            entity.IssueDate = issue;
            entity.ExpiryDate = expiry;
            entity.IssuePlace = place.Length == 0 ? null : place;
            entity.Notes = notes.Length == 0 ? null : notes;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> DeleteDocument(int id)
        {
            var entity = await _db.EmployeeDocuments.FirstOrDefaultAsync(d => d.Id == id);
            if (entity == null) return ResponseDTO.Error("Document not found");
            await RemoveFileAsync(entity.FileId);
            _db.EmployeeDocuments.Remove(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        private async Task<List<EmployeeDocumentDto>> ToDocumentDtos(List<EmployeeDocumentModel> rows)
        {
            var people = await PeopleAsync(rows.Select(r => r.UserId));
            var files = await FileNamesAsync(rows.Select(r => r.FileId));
            var today = DateTime.Now.Date;
            return rows.Select(d =>
            {
                people.TryGetValue(d.UserId, out var p);
                int? left = d.ExpiryDate.HasValue ? (int)(d.ExpiryDate.Value.Date - today).TotalDays : null;
                var alertDays = d.DocumentType?.AlertDaysBefore ?? 30;
                return new EmployeeDocumentDto
                {
                    Id = d.Id,
                    UserId = d.UserId,
                    WorkerCode = p?.Code,
                    WorkerName = p?.Name,
                    DepartmentCode = p?.Department,
                    DocumentTypeId = d.DocumentTypeId,
                    DocumentTypeName = d.DocumentType?.Name,
                    Number = d.Number,
                    IssueDate = d.IssueDate,
                    ExpiryDate = d.ExpiryDate,
                    IssuePlace = d.IssuePlace,
                    Notes = d.Notes,
                    FileId = d.FileId,
                    FileName = d.FileId.HasValue && files.TryGetValue(d.FileId.Value, out var fn) ? fn : null,
                    DaysLeft = left,
                    State = left == null ? DocumentState.NoExpiry
                        : left < 0 ? DocumentState.Expired
                        : left <= alertDays ? DocumentState.ExpiringSoon
                        : DocumentState.Valid,
                };
            }).ToList();
        }

        // ================================================================== contracts

        public async Task<ResponseDTO> GetContracts(int? userId, ContractStatus? status, int? endingWithinDays, string? search)
        {
            var q = _db.EmployeeContracts.AsNoTracking().AsQueryable();
            if (userId.HasValue) q = q.Where(c => c.UserId == userId);
            if (status.HasValue) q = q.Where(c => c.Status == status);
            if (endingWithinDays.HasValue)
            {
                var limit = DateTime.Now.Date.AddDays(endingWithinDays.Value);
                q = q.Where(c => c.Status == ContractStatus.Active && c.EndDate != null && c.EndDate <= limit);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                var ids = _db.Users.Where(u => (u.FirstName + " " + u.LastName).Contains(s) || (u.UniqueId != null && u.UniqueId.Contains(s))).Select(u => u.Id);
                q = q.Where(c => ids.Contains(c.UserId) || c.ContractNumber.Contains(s));
            }
            var rows = await q.OrderBy(c => c.Status).ThenBy(c => c.EndDate == null).ThenBy(c => c.EndDate).Take(3000).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToContractDtos(rows));
        }

        public async Task<ResponseDTO> GetMyContracts(int userId)
        {
            var rows = await _db.EmployeeContracts.AsNoTracking().Where(c => c.UserId == userId).OrderByDescending(c => c.StartDate).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToContractDtos(rows));
        }

        public async Task<ResponseDTO> SaveContract(SaveEmployeeContract dto, int currentUserId)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var errors = new List<string>();
            var number = (dto.ContractNumber ?? "").Trim();
            var start = TimeRequestHelpers.ParseDate(dto.StartDate);
            var end = ParseOptionalDate(dto.EndDate, "End date", errors);
            ValidateContract(errors, number, dto.Kind, start, end, dto.ProbationDays, dto.JobTitle, dto.Notes);
            if (!await _db.Users.AnyAsync(u => u.Id == dto.UserId)) errors.Add("Employee not found");
            // codes already on the contract stay allowed even if they were deactivated since
            var keepCodes = dto.Id is int cid && cid > 0
                ? await _db.EmployeeContractSalaryLines.Where(l => l.ContractId == cid).Select(l => l.SalaryCodeId).ToListAsync()
                : new List<int>();
            var lines = await BuildSalaryLinesAsync(dto.SalaryLines, keepCodes, errors);
            var leaveTypeId = dto.LeaveTypeId;
            if (leaveTypeId == null && (dto.Id ?? 0) == 0)
                leaveTypeId = await _db.Users.Where(u => u.Id == dto.UserId).Select(u => u.LeaveTypeId).FirstOrDefaultAsync();
            if (leaveTypeId.HasValue && !await _db.LeaveTypes!.AnyAsync(l => l.Id == leaveTypeId)) errors.Add("Leave type not found");
            if (errors.Count > 0) return Fail(errors);

            var ownId = dto.Id ?? 0;
            if (await _db.EmployeeContracts.AnyAsync(c => c.Id != ownId && c.ContractNumber == number))
                return ResponseDTO.Error("A contract with this number already exists");
            var overlap = await OverlapAsync(dto.UserId, ownId, start!.Value, end);
            if (overlap != null) return ResponseDTO.Error(overlap);

            EmployeeContractModel entity;
            var isNew = ownId == 0;
            if (!isNew)
            {
                var found = await _db.EmployeeContracts.FirstOrDefaultAsync(c => c.Id == ownId);
                if (found == null) return ResponseDTO.Error("Contract not found");
                if (found.UserId != dto.UserId) return ResponseDTO.Error("The employee of a contract can't change");
                if (found.Status != ContractStatus.Active) return ResponseDTO.Error("Only an active contract can be edited");
                entity = found;
                if (entity.EndDate != end) entity.EndAlertSentFor = null;
                entity.UpdatedBy = currentUserId;
            }
            else
            {
                entity = new EmployeeContractModel { UserId = dto.UserId, Status = ContractStatus.Active, CreatedBy = currentUserId, UpdatedBy = currentUserId };
                _db.EmployeeContracts.Add(entity);
            }
            entity.ContractNumber = number;
            entity.Kind = dto.Kind;
            entity.StartDate = start.Value;
            entity.EndDate = dto.Kind == ContractKind.Limited ? end : null;
            entity.ProbationDays = dto.ProbationDays;
            entity.JobTitle = Clean(dto.JobTitle);
            entity.LeaveTypeId = leaveTypeId;
            entity.Notes = Clean(dto.Notes);
            if (!isNew) _db.EmployeeContractSalaryLines.RemoveRange(await _db.EmployeeContractSalaryLines.Where(l => l.ContractId == entity.Id).ToListAsync());
            foreach (var l in lines) entity.SalaryLines.Add(l);
            await SyncEmployeeLeaveTypeAsync(entity);
            await _db.SaveChangesAsync();

            // the first contract with a probation period starts the probation
            if (isNew && dto.ProbationDays > 0
                && !await _db.EmployeeContracts.AnyAsync(c => c.UserId == dto.UserId && c.Id != entity.Id)
                && !await _db.Probations.AnyAsync(p => p.UserId == dto.UserId))
            {
                var last = start.Value.AddDays(dto.ProbationDays - 1);
                _db.Probations.Add(new ProbationModel
                {
                    UserId = dto.UserId,
                    ContractId = entity.Id,
                    StartDate = start.Value,
                    EndDate = last,
                    OriginalEndDate = last,
                    Status = ProbationStatus.InProgress,
                    CreatedBy = currentUserId,
                });
                await _db.SaveChangesAsync();
            }
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> RenewContract(RenewEmployeeContract dto, int currentUserId)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var old = await _db.EmployeeContracts.FirstOrDefaultAsync(c => c.Id == dto.ContractId);
            if (old == null) return ResponseDTO.Error("Contract not found");
            if (old.Status != ContractStatus.Active) return ResponseDTO.Error("Only an active contract can be renewed");

            var errors = new List<string>();
            var number = (dto.ContractNumber ?? "").Trim();
            var start = TimeRequestHelpers.ParseDate(dto.StartDate) ?? (old.EndDate?.AddDays(1));
            var end = ParseOptionalDate(dto.EndDate, "End date", errors);
            ValidateContract(errors, number, dto.Kind, start, end, 0, dto.JobTitle ?? old.JobTitle, dto.Notes);
            // no salary lines sent = same salary as the renewed contract
            var oldLines = await _db.EmployeeContractSalaryLines.AsNoTracking().Where(l => l.ContractId == old.Id).ToListAsync();
            var lines = dto.SalaryLines == null
                ? oldLines.Select(l => new EmployeeContractSalaryLineModel { SalaryCodeId = l.SalaryCodeId, Amount = l.Amount }).ToList()
                : await BuildSalaryLinesAsync(dto.SalaryLines, oldLines.Select(l => l.SalaryCodeId).ToList(), errors);
            var renewLeaveType = dto.LeaveTypeId ?? old.LeaveTypeId;
            if (dto.LeaveTypeId.HasValue && !await _db.LeaveTypes!.AnyAsync(l => l.Id == dto.LeaveTypeId)) errors.Add("Leave type not found");
            if (start.HasValue && start <= old.StartDate) errors.Add("The renewal must start after the current contract started");
            if (errors.Count > 0) return Fail(errors);
            if (await _db.EmployeeContracts.AnyAsync(c => c.ContractNumber == number))
                return ResponseDTO.Error("A contract with this number already exists");

            // the current contract ends the day before the renewal
            old.Status = ContractStatus.Renewed;
            old.EndDate = start!.Value.AddDays(-1);
            old.UpdatedBy = currentUserId;
            var overlap = await OverlapAsync(old.UserId, old.Id, start.Value, end);
            if (overlap != null) return ResponseDTO.Error(overlap);

            var renewed = new EmployeeContractModel
            {
                UserId = old.UserId,
                ContractNumber = number,
                Kind = dto.Kind,
                StartDate = start.Value,
                EndDate = dto.Kind == ContractKind.Limited ? end : null,
                ProbationDays = 0,
                JobTitle = Clean(dto.JobTitle) ?? old.JobTitle,
                SalaryLines = lines,
                LeaveTypeId = renewLeaveType,
                Notes = Clean(dto.Notes),
                Status = ContractStatus.Active,
                RenewedFromId = old.Id,
                CreatedBy = currentUserId,
                UpdatedBy = currentUserId,
            };
            _db.EmployeeContracts.Add(renewed);
            await SyncEmployeeLeaveTypeAsync(renewed);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, renewed.Id);
        }

        public async Task<ResponseDTO> EndContract(EndEmployeeContract dto, int currentUserId)
        {
            var c = await _db.EmployeeContracts.FirstOrDefaultAsync(x => x.Id == (dto == null ? 0 : dto.ContractId));
            if (c == null) return ResponseDTO.Error("Contract not found");
            if (c.Status != ContractStatus.Active) return ResponseDTO.Error("The contract is not active");
            var end = TimeRequestHelpers.ParseDate(dto!.EndDate) ?? DateTime.Now.Date;
            if (end < c.StartDate) return ResponseDTO.Error("The end date must be on or after the start date");
            var notes = (dto.Notes ?? "").Trim();
            if (notes.Length > 500) return ResponseDTO.Error("Notes can't be longer than 500 characters");
            c.Status = ContractStatus.Ended;
            c.EndDate = end;
            if (notes.Length > 0) c.Notes = notes;
            c.UpdatedBy = currentUserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Ended");
        }

        public async Task<ResponseDTO> DeleteContract(int id)
        {
            var c = await _db.EmployeeContracts.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return ResponseDTO.Error("Contract not found");
            if (await _db.EmployeeContracts.AnyAsync(x => x.RenewedFromId == id))
                return ResponseDTO.Error("This contract was renewed: it is kept in the history");
            if (await _db.Probations.AnyAsync(p => p.ContractId == id && p.Status != ProbationStatus.InProgress))
                return ResponseDTO.Error("The probation of this contract was already evaluated: end the contract instead");
            var probation = await _db.Probations.Include(p => p.Evaluations).FirstOrDefaultAsync(p => p.ContractId == id);
            if (probation != null)
            {
                if (probation.Evaluations.Count > 0) return ResponseDTO.Error("The probation of this contract has evaluations: end the contract instead");
                _db.Probations.Remove(probation);
            }
            // a renewal deleted by mistake: the previous contract is active again
            if (c.RenewedFromId.HasValue)
            {
                var previous = await _db.EmployeeContracts.FirstOrDefaultAsync(x => x.Id == c.RenewedFromId);
                if (previous != null && previous.Status == ContractStatus.Renewed)
                {
                    previous.Status = ContractStatus.Active;
                    previous.EndDate = previous.Kind == ContractKind.Limited ? c.StartDate.AddDays(-1) : null;
                }
            }
            await RemoveFileAsync(c.FileId);
            _db.EmployeeContracts.Remove(c);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        private void ValidateContract(List<string> errors, string number, ContractKind kind, DateTime? start, DateTime? end, int probationDays,
            string? jobTitle, string? notes)
        {
            if (number.Length == 0) errors.Add("Contract number is required");
            else if (number.Length > 50) errors.Add("Contract number can't be longer than 50 characters");
            if (!Enum.IsDefined(kind)) errors.Add("Contract type is not valid");
            if (start == null) errors.Add("Start date is required (yyyy-MM-dd)");
            if (kind == ContractKind.Limited && end == null && !errors.Any(e => e.StartsWith("End date"))) errors.Add("End date is required for a limited contract");
            if (kind == ContractKind.Limited && start.HasValue && end.HasValue && end <= start) errors.Add("The end date must be after the start date");
            if (probationDays < 0 || probationDays > MaxProbationDays) errors.Add($"Probation days must be between 0 and {MaxProbationDays}");
            if (kind == ContractKind.Limited && start.HasValue && end.HasValue && probationDays > (end.Value - start.Value).TotalDays)
                errors.Add("The probation can't be longer than the contract");
            if ((jobTitle ?? "").Trim().Length > 100) errors.Add("Job title can't be longer than 100 characters");
            if ((notes ?? "").Trim().Length > 500) errors.Add("Notes can't be longer than 500 characters");
        }

        /// <summary>
        /// Checks the salary details of a contract: known codes (active, or already on the contract), each code once,
        /// amounts above 0, and, when there are lines, one line for the basic salary.
        /// </summary>
        private async Task<List<EmployeeContractSalaryLineModel>> BuildSalaryLinesAsync(List<SalaryLineInput>? input, ICollection<int> keepCodes, List<string> errors)
        {
            var result = new List<EmployeeContractSalaryLineModel>();
            if (input == null || input.Count == 0) return result;
            if (input.Count > 50) { errors.Add("A contract can't have more than 50 salary lines"); return result; }

            var ids = input.Select(i => i.SalaryCodeId).Distinct().ToList();
            var codes = await _db.SalaryCodes.AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
            if (input.Count != ids.Count) errors.Add("Each salary code can be used once in a contract");
            foreach (var i in input)
            {
                if (!codes.TryGetValue(i.SalaryCodeId, out var code)) { errors.Add("Salary code not found"); continue; }
                if (!code.IsActive && !keepCodes.Contains(code.Id)) errors.Add($"Salary code {code.Code} is inactive");
                if (i.Amount <= 0 || i.Amount > 10_000_000) errors.Add($"The amount of {code.Name} must be more than 0 and at most 10,000,000");
                if (decimal.Round(i.Amount, 2) != i.Amount) errors.Add($"The amount of {code.Name} can have at most 2 decimals");
                if (result.All(r => r.SalaryCodeId != i.SalaryCodeId))
                    result.Add(new EmployeeContractSalaryLineModel { SalaryCodeId = i.SalaryCodeId, Amount = i.Amount });
            }
            if (codes.Count > 0 && !codes.Values.Any(c => c.IsBasic))
            {
                var basic = await _db.SalaryCodes.AsNoTracking().Where(c => c.IsBasic).Select(c => c.Name).FirstOrDefaultAsync();
                errors.Add(basic == null
                    ? "Set one salary code as the basic salary first (salary codes setup)"
                    : $"The salary details must include the basic salary ({basic})");
            }
            return result;
        }

        /// <summary>Two active contracts of one employee can't cover the same day.</summary>
        private async Task<string?> OverlapAsync(int userId, int exceptId, DateTime start, DateTime? end)
        {
            var last = end ?? DateTime.MaxValue.Date;
            var clash = await _db.EmployeeContracts.AsNoTracking()
                .Where(c => c.Id != exceptId && c.UserId == userId && c.Status == ContractStatus.Active
                            && c.StartDate <= last && (c.EndDate == null || c.EndDate >= start))
                .Select(c => c.ContractNumber)
                .FirstOrDefaultAsync();
            return clash == null ? null : $"The employee has an active contract ({clash}) in this period: renew or end it instead";
        }

        private async Task<List<EmployeeContractDto>> ToContractDtos(List<EmployeeContractModel> rows)
        {
            var people = await PeopleAsync(rows.Select(r => r.UserId));
            var files = await FileNamesAsync(rows.Select(r => r.FileId));
            var salary = await SalaryLinesAsync(rows.Select(r => r.Id).ToList());
            var leaveIds = rows.Where(r => r.LeaveTypeId.HasValue).Select(r => r.LeaveTypeId!.Value).Distinct().ToList();
            var leaveNames = leaveIds.Count == 0 ? new Dictionary<int, string>()
                : await _db.LeaveTypes!.AsNoTracking().Where(l => leaveIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => l.Name);
            var today = DateTime.Now.Date;
            return rows.Select(c =>
            {
                people.TryGetValue(c.UserId, out var p);
                int? left = c.Status == ContractStatus.Active && c.EndDate.HasValue ? (int)(c.EndDate.Value.Date - today).TotalDays : null;
                var sl = salary.TryGetValue(c.Id, out var found) ? found : new List<SalaryLineDto>();
                return new EmployeeContractDto
                {
                    Id = c.Id,
                    UserId = c.UserId,
                    WorkerCode = p?.Code,
                    WorkerName = p?.Name,
                    DepartmentCode = p?.Department,
                    ContractNumber = c.ContractNumber,
                    Kind = c.Kind,
                    StartDate = c.StartDate,
                    EndDate = c.EndDate,
                    ProbationDays = c.ProbationDays,
                    JobTitle = c.JobTitle,
                    LeaveTypeId = c.LeaveTypeId,
                    LeaveTypeName = c.LeaveTypeId.HasValue && leaveNames.TryGetValue(c.LeaveTypeId.Value, out var ln) ? ln : null,
                    SalaryLines = sl,
                    BasicSalary = sl.Where(l => l.IsBasic).Select(l => (decimal?)l.Amount).FirstOrDefault(),
                    AllowancesTotal = sl.Count > 0 ? sl.Where(l => !l.IsBasic).Sum(l => l.Amount) : null,
                    TotalSalary = sl.Count > 0 ? sl.Sum(l => l.Amount) : null,
                    Status = c.Status,
                    IsExpired = left < 0,
                    DaysLeft = left,
                    RenewedFromId = c.RenewedFromId,
                    Notes = c.Notes,
                    FileId = c.FileId,
                    FileName = c.FileId.HasValue && files.TryGetValue(c.FileId.Value, out var fn) ? fn : null,
                };
            }).ToList();
        }

        /// <summary>The contract in force today decides the employee's annual leave type.</summary>
        private async Task SyncEmployeeLeaveTypeAsync(EmployeeContractModel c)
        {
            var today = DateTime.Now.Date;
            if (c.LeaveTypeId == null || c.Status != ContractStatus.Active || c.StartDate > today || (c.EndDate.HasValue && c.EndDate < today)) return;
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == c.UserId);
            if (user != null && user.LeaveTypeId != c.LeaveTypeId) user.LeaveTypeId = c.LeaveTypeId;
        }

        /// <summary>Salary lines of contracts, basic salary first, then by the code's order.</summary>
        private async Task<Dictionary<int, List<SalaryLineDto>>> SalaryLinesAsync(List<int> contractIds)
        {
            if (contractIds.Count == 0) return new();
            var rows = await _db.EmployeeContractSalaryLines.AsNoTracking()
                .Where(l => contractIds.Contains(l.ContractId))
                .Select(l => new { l.ContractId, l.SalaryCodeId, l.SalaryCode!.Code, l.SalaryCode.Name, l.SalaryCode.IsBasic, l.SalaryCode.SortOrder, l.Amount })
                .ToListAsync();
            return rows.GroupBy(r => r.ContractId).ToDictionary(g => g.Key, g => g
                .OrderByDescending(r => r.IsBasic).ThenBy(r => r.SortOrder).ThenBy(r => r.Code)
                .Select(r => new SalaryLineDto { SalaryCodeId = r.SalaryCodeId, Code = r.Code, Name = r.Name, IsBasic = r.IsBasic, Amount = r.Amount })
                .ToList());
        }

        // ================================================================== files

        public async Task<ResponseDTO> UploadFile(RecruitmentEntity entity, int id, Stream content, string fileName, long length, int currentUserId)
        {
            int tenantId;
            if (entity == RecruitmentEntity.EmployeeDocument)
            {
                var d = await _db.EmployeeDocuments.FirstOrDefaultAsync(x => x.Id == id);
                if (d == null) return ResponseDTO.Error("Document not found");
                tenantId = d.TenantId;
                var saved = await _files.SaveAsync(entity, id, RecruitmentFileCategory.IdDocument, content, fileName, length, tenantId, currentUserId, null);
                if (!saved.Ok) return ResponseDTO.Error(saved.Error ?? "Upload failed");
                await RemoveFileAsync(d.FileId);
                await _db.SaveChangesAsync();
                d.FileId = saved.File!.Id;
            }
            else if (entity == RecruitmentEntity.EmployeeContract)
            {
                var c = await _db.EmployeeContracts.FirstOrDefaultAsync(x => x.Id == id);
                if (c == null) return ResponseDTO.Error("Contract not found");
                tenantId = c.TenantId;
                var saved = await _files.SaveAsync(entity, id, RecruitmentFileCategory.Other, content, fileName, length, tenantId, currentUserId, null);
                if (!saved.Ok) return ResponseDTO.Error(saved.Error ?? "Upload failed");
                await RemoveFileAsync(c.FileId);
                await _db.SaveChangesAsync();
                c.FileId = saved.File!.Id;
            }
            else return ResponseDTO.Error("Invalid data");

            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Uploaded");
        }

        public async Task<(RecruitmentFileModel File, Stream Content)?> Download(int fileId, int currentUserId, bool isHr)
        {
            var f = await _db.RecruitmentFiles.FirstOrDefaultAsync(x => x.Id == fileId && !x.IsDeleted
                && (x.Entity == RecruitmentEntity.EmployeeDocument || x.Entity == RecruitmentEntity.EmployeeContract));
            if (f == null) return null;
            if (!isHr)
            {
                var owner = f.Entity == RecruitmentEntity.EmployeeDocument
                    ? await _db.EmployeeDocuments.Where(d => d.Id == f.EntityId && d.FileId == f.Id).Select(d => (int?)d.UserId).FirstOrDefaultAsync()
                    : await _db.EmployeeContracts.Where(c => c.Id == f.EntityId && c.FileId == f.Id).Select(c => (int?)c.UserId).FirstOrDefaultAsync();
                if (owner != currentUserId) return null;
            }
            return await _files.OpenAsync(f);
        }

        /// <summary>The replaced / deleted copy is marked deleted (kept on disk for the audit trail).</summary>
        private async Task RemoveFileAsync(int? fileId)
        {
            if (!fileId.HasValue) return;
            var f = await _db.RecruitmentFiles.FirstOrDefaultAsync(x => x.Id == fileId);
            if (f != null)
            {
                f.IsDeleted = true;
                f.UpdatedAt = DateTime.UtcNow;
            }
        }

        // ================================================================== helpers

        private sealed record Person(string? Code, string Name, string? Department);

        private async Task<Dictionary<int, Person>> PeopleAsync(IEnumerable<int> ids)
        {
            var list = ids.Distinct().ToList();
            return await _db.Users.AsNoTracking().Where(u => list.Contains(u.Id))
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName, u.DepartmentCode })
                .ToDictionaryAsync(u => u.Id, u => new Person(u.UniqueId, u.Name.Trim(), u.DepartmentCode));
        }

        private async Task<Dictionary<int, string>> FileNamesAsync(IEnumerable<int?> ids)
        {
            var list = ids.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
            if (list.Count == 0) return new Dictionary<int, string>();
            return await _db.RecruitmentFiles.AsNoTracking().Where(f => list.Contains(f.Id) && !f.IsDeleted)
                .ToDictionaryAsync(f => f.Id, f => f.FileName);
        }

        private static DateTime? ParseOptionalDate(string? value, string field, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var d = TimeRequestHelpers.ParseDate(value);
            if (d == null) errors.Add($"{field} is not valid (yyyy-MM-dd)");
            return d;
        }

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private static ResponseDTO Fail(List<string> errors) =>
            ResponseDTO.ErrorData(errors.Count == 1 ? errors[0] : "Validation failed", errors);
    }
}

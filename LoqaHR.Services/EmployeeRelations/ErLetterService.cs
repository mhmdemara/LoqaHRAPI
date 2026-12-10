using System.Security.Cryptography;
using System.Text;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Dtos.EmployeeRelations;
using LoqaHR.Services.EmailSender;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.EmployeeRelations
{
    /// <summary>
    /// Official letters and the internal e-signature. HR issues a letter from a template (filled for the
    /// employee and case) or free text; its text is frozen. The employee reads it and signs with a one-time
    /// code (e-mail, else app notification): the signature keeps the SHA-256 of the text, the time, IP and
    /// browser, so a later change of the text shows as an invalid signature. If he refuses, HR records it.
    /// The same signing serves policies that ask for a signed acknowledgement.
    /// </summary>
    public interface IErLetterService
    {
        Task<ResponseDTO> Letters(int? userId, ErLetterType? type, bool unsignedOnly, string? search);
        Task<ResponseDTO> Render(RenderLetterDto dto);
        Task<ResponseDTO> Issue(IssueLetterDto dto, int userId);
        Task<ResponseDTO> Refusal(RefusalDto dto, int userId);
        Task<ResponseDTO> MarkRead(int letterId, int userId);
        Task<ResponseDTO> RequestCode(SignRequestDto dto, int userId);
        Task<ResponseDTO> Confirm(SignConfirmDto dto, int userId, string? ip, string? userAgent);
        Task<ResponseDTO> Mine(int userId);
    }

    public class ErLetterService : IErLetterService
    {
        private const int CodeMinutes = 10;
        private const int MaxAttempts = 5;
        private readonly ErCore _core;
        private readonly IAppEmailSender _email;
        private readonly IErPenaltyService _penalties;
        private readonly IErComplaintService _complaints;
        private readonly IErPolicyService _policies;

        public ErLetterService(ErCore core, IAppEmailSender email, IErPenaltyService penalties, IErComplaintService complaints, IErPolicyService policies)
        {
            _core = core;
            _email = email;
            _penalties = penalties;
            _complaints = complaints;
            _policies = policies;
        }

        public async Task<ResponseDTO> Letters(int? userId, ErLetterType? type, bool unsignedOnly, string? search)
        {
            var q = _core.Db.ErLetters.AsQueryable();
            if (userId.HasValue) q = q.Where(l => l.UserId == userId);
            if (type.HasValue) q = q.Where(l => l.Type == type);
            if (unsignedOnly) q = q.Where(l => l.RequiresSignature && l.SignedAt == null && l.RefusedAt == null);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(l => l.LetterNumber.Contains(s) || l.Subject.Contains(s)
                                 || _core.Db.Users.Any(u => u.Id == l.UserId && ((u.FirstName + " " + u.LastName).Contains(s) || u.UniqueId!.Contains(s))));
            }
            return ResponseDTO.Succeeded(ErCore.Ok, await _core.LettersAsync(q.Take(500)));
        }

        public async Task<ResponseDTO> Render(RenderLetterDto dto)
        {
            var t = await _core.Db.ErLetterTemplates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == dto.TemplateId);
            if (t == null) return ResponseDTO.Error("Template not found");
            var c = dto.CaseId.HasValue ? await _core.Db.ErCases.AsNoTracking().FirstOrDefaultAsync(x => x.Id == dto.CaseId && x.UserId == dto.UserId) : null;
            var p = c == null ? null : await _core.Db.ErPenalties.AsNoTracking().FirstOrDefaultAsync(x => x.CaseId == c.Id);
            var (subject, body) = await _core.RenderAsync(t.Subject, t.Body, dto.UserId, c, p);
            return ResponseDTO.Succeeded(ErCore.Ok, new { subject, body, t.Type, t.RequiresSignature });
        }

        public async Task<ResponseDTO> Issue(IssueLetterDto dto, int userId)
        {
            var errors = new List<string>();
            var subject = ErCore.Clean(dto.Subject, 300);
            var body = dto.Body?.Trim();
            if (subject == null) errors.Add("Subject is required");
            if (string.IsNullOrEmpty(body)) errors.Add("Write the letter");
            else if (body.Length > 10000) errors.Add("The letter is too long");
            if (!Enum.IsDefined(dto.Type)) errors.Add("Invalid type");
            if (!await _core.Db.Users.AnyAsync(u => u.Id == dto.UserId)) errors.Add("Employee not found");
            if (dto.CaseId.HasValue && !await _core.Db.ErCases.AnyAsync(c => c.Id == dto.CaseId && c.UserId == dto.UserId)) errors.Add("Case not found");
            if (errors.Count > 0) return ErCore.Fail(errors);
            var l = await _core.IssueAsync(dto.Type, dto.UserId, subject!, body!, dto.RequiresSignature, userId, dto.CaseId, null);
            await _core.Db.SaveChangesAsync();
            await _core.NotifyAsync(dto.UserId, $"خطاب رسمي جديد: {l.Subject}", $"New official letter: {l.Subject}");
            return ResponseDTO.Succeeded("Issued", new { l.Id, l.LetterNumber });
        }

        public async Task<ResponseDTO> Refusal(RefusalDto dto, int userId)
        {
            var l = await _core.Db.ErLetters.FirstOrDefaultAsync(x => x.Id == dto.LetterId);
            if (l == null) return ResponseDTO.Error("Letter not found");
            if (l.SignedAt != null) return ResponseDTO.Error("The letter is signed");
            var note = ErCore.Clean(dto.Note, 1000);
            if (note == null) return ResponseDTO.Error("Write what happened and the witnesses");
            l.RefusedAt = DateTime.UtcNow;
            l.RefusalNote = note;
            l.UpdatedBy = userId;
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> MarkRead(int letterId, int userId)
        {
            var l = await _core.Db.ErLetters.FirstOrDefaultAsync(x => x.Id == letterId && x.UserId == userId);
            if (l == null) return ResponseDTO.Error("Letter not found");
            l.ReadAt ??= DateTime.UtcNow;
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded(ErCore.Ok);
        }

        // ------------------------------------------------------------------ signing

        /// <summary>The text to sign, if the caller may sign this document now.</summary>
        private async Task<(string? Text, string? Error, ErLetterModel? Letter, ErPolicyDto? Policy)> SignableAsync(SignedDocumentType type, int id, int userId)
        {
            if (type == SignedDocumentType.Letter)
            {
                var l = await _core.Db.ErLetters.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
                if (l == null) return (null, "Letter not found", null, null);
                if (!l.RequiresSignature) return (null, "This letter needs no signature", null, null);
                if (l.SignedAt != null) return (null, "Already signed", null, null);
                return (ErCore.LetterText(l), null, l, null);
            }
            if (type == SignedDocumentType.Policy)
            {
                var p = (await _policies.MineAsync(userId)).FirstOrDefault(x => x.Id == id);
                if (p == null) return (null, "Policy not found", null, null);
                if (!p.RequiresSignature) return (null, "This policy needs no signature", null, null);
                if (p.MyAcknowledgedAt != null) return (null, "Already acknowledged", null, null);
                var model = await _core.Db.ErPolicies.AsNoTracking().FirstAsync(x => x.Id == id);
                return (ErCore.PolicyText(model), null, null, p);
            }
            return (null, "Invalid document", null, null);
        }

        private static string CodeHash(string code, SignedDocumentType type, int id, int userId) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{code}:{(int)type}:{id}:{userId}"))).ToLowerInvariant();

        public async Task<ResponseDTO> RequestCode(SignRequestDto dto, int userId)
        {
            var (text, error, _, _) = await SignableAsync(dto.DocumentType, dto.DocumentId, userId);
            if (text == null) return ResponseDTO.Error(error!);
            var now = DateTime.UtcNow;
            var last = await _core.Db.ErSignCodes.Where(c => c.UserId == userId && c.DocumentType == dto.DocumentType && c.DocumentId == dto.DocumentId)
                .OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            if (last != null && last.CreatedAt > now.AddSeconds(-60) && last.UsedAt == null) return ResponseDTO.Error("Wait a minute before asking for a new code");
            var today = await _core.Db.ErSignCodes.CountAsync(c => c.UserId == userId && c.CreatedAt > now.AddDays(-1));
            if (today >= 20) return ResponseDTO.Error("Too many codes today: try again tomorrow");

            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            _core.Db.ErSignCodes.Add(new ErSignCodeModel
            {
                DocumentType = dto.DocumentType, DocumentId = dto.DocumentId, UserId = userId, CodeHash = CodeHash(code, dto.DocumentType, dto.DocumentId, userId),
                ExpiresAt = now.AddMinutes(CodeMinutes), CreatedAt = now, CreatedBy = userId,
            });
            await _core.Db.SaveChangesAsync();

            var email = await _core.Db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync();
            var sent = new SignCodeSentDto { ExpiresAt = now.AddMinutes(CodeMinutes) };
            if (!string.IsNullOrWhiteSpace(email))
            {
                try
                {
                    await _email.SendEmailAsync(email, "رمز التوقيع الإلكتروني | E-signature code",
                        $"<div dir='rtl'><p>رمز التوقيع: <b style='font-size:20px;letter-spacing:3px'>{code}</b></p><p>صالح لمدة {CodeMinutes} دقائق. لا تشاركه مع أحد.</p></div>" +
                        $"<p>Your signing code is <b>{code}</b>. It is valid for {CodeMinutes} minutes. Do not share it.</p>");
                    sent.Channel = "Email";
                    sent.SentTo = Mask(email);
                    return ResponseDTO.Succeeded("Sent", sent);
                }
                catch { /* fall back to the app notification */ }
            }
            await _core.NotifyAsync(userId, $"رمز التوقيع: {code} (صالح {CodeMinutes} دقائق)", $"Signing code: {code}");
            sent.Channel = "Push";
            return ResponseDTO.Succeeded("Sent", sent);
        }

        private static string Mask(string email)
        {
            var at = email.IndexOf('@');
            if (at <= 1) return "***" + email[Math.Max(0, at)..];
            return email[0] + new string('*', Math.Min(6, at - 1)) + email[at..];
        }

        public async Task<ResponseDTO> Confirm(SignConfirmDto dto, int userId, string? ip, string? userAgent)
        {
            var (text, error, letter, policy) = await SignableAsync(dto.DocumentType, dto.DocumentId, userId);
            if (text == null) return ResponseDTO.Error(error!);
            var now = DateTime.UtcNow;
            var row = await _core.Db.ErSignCodes.Where(c => c.UserId == userId && c.DocumentType == dto.DocumentType && c.DocumentId == dto.DocumentId && c.UsedAt == null)
                .OrderByDescending(c => c.Id).FirstOrDefaultAsync();
            if (row == null || row.ExpiresAt < now) return ResponseDTO.Error("The code expired: ask for a new one");
            if (row.Attempts >= MaxAttempts) return ResponseDTO.Error("Too many wrong attempts: ask for a new code");
            var given = Encoding.ASCII.GetBytes(CodeHash((dto.Code ?? "").Trim(), dto.DocumentType, dto.DocumentId, userId));
            if (!CryptographicOperations.FixedTimeEquals(given, Encoding.ASCII.GetBytes(row.CodeHash)))
            {
                row.Attempts++;
                await _core.Db.SaveChangesAsync();
                return ResponseDTO.Error("Wrong code");
            }
            row.UsedAt = now;
            var sig = new ErSignatureModel
            {
                DocumentType = dto.DocumentType, DocumentId = dto.DocumentId, Version = policy?.Version, UserId = userId, DocumentHash = ErCore.Hash(text),
                SignedAt = now, IpAddress = ip?.Length > 64 ? ip[..64] : ip, UserAgent = userAgent?.Length > 300 ? userAgent[..300] : userAgent,
                Channel = await _core.Db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync() is { Length: > 0 } ? "Email" : "Push",
                CreatedBy = userId,
            };
            _core.Db.ErSignatures.Add(sig);
            await _core.Db.SaveChangesAsync();
            if (letter != null)
            {
                letter.SignedAt = now;
                letter.ReadAt ??= now;
                letter.SignatureId = sig.Id;
            }
            if (policy != null)
                _core.Db.ErPolicyAcks.Add(new ErPolicyAckModel { PolicyId = policy.Id, Version = policy.Version, UserId = userId, AcknowledgedAt = now, SignatureId = sig.Id, CreatedBy = userId });
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Signed", new { sig.Id, sig.DocumentHash, sig.SignedAt });
        }

        // ------------------------------------------------------------------ employee page

        public async Task<ResponseDTO> Mine(int userId)
        {
            var (_, appealDays, _, _, _) = await _core.SettingsAsync();
            var dto = new MyRelationsDto
            {
                Penalties = await _penalties.ForUserAsync(userId),
                Letters = await _core.LettersAsync(_core.Db.ErLetters.Where(l => l.UserId == userId)),
                Complaints = await _complaints.MineAsync(userId),
                Policies = await _policies.MineAsync(userId),
                AppealDays = appealDays,
            };
            // open investigations he was summoned to: the case and the sessions' dates, nothing more
            var summoned = await _core.Db.ErCases.AsNoTracking().Include(c => c.Violation).Include(c => c.Sessions)
                .Where(c => c.UserId == userId && c.Status == ErCaseStatus.UnderInvestigation
                            && _core.Db.ErLetters.Any(l => l.CaseId == c.Id && l.Type == ErLetterType.InvestigationSummons))
                .ToListAsync();
            dto.Summons = summoned.Select(c => new ErCaseDto
            {
                Id = c.Id, CaseNumber = c.CaseNumber, ViolationName = c.Violation?.Name, IncidentDate = c.IncidentDate, Status = c.Status,
                EmployeeStatement = c.EmployeeStatement, StatementAt = c.StatementAt,
                Sessions = c.Sessions.OrderBy(s => s.SessionAt).Select(s => new ErSessionDto { Id = s.Id, SessionAt = s.SessionAt, Location = s.Location }).ToList(),
            }).ToList();
            return ResponseDTO.Succeeded(ErCore.Ok, dto);
        }
    }
}

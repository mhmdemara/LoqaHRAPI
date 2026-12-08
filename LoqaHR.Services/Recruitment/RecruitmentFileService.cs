using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

/// <summary>Where uploaded recruitment files are kept (OUTSIDE wwwroot: never served as static files).</summary>
public class RecruitmentFileOptions
{
    /// <summary>Absolute folder. Default (see ServiceExtensions snippet): {ContentRoot}/App_Data/RecruitmentFiles.</summary>
    public string RootFolder { get; set; } = string.Empty;

    public long MaxBytes { get; set; } = 5 * 1024 * 1024;
}

public sealed class RecruitmentFileResult
{
    public RecruitmentFileModel? File { get; init; }
    public string? Error { get; init; }
    public bool Ok => File != null;
}

public interface IRecruitmentFileService
{
    /// <summary>Validates (size, extension, real file type) and stores the file. Caller saves the DbContext.</summary>
    Task<RecruitmentFileResult> SaveAsync(RecruitmentEntity entity, int entityId, RecruitmentFileCategory category,
        Stream content, string fileName, long length, int tenantId, int? userId, int? candidateId);

    Task<(RecruitmentFileModel File, Stream Content)?> OpenAsync(RecruitmentFileModel file);

    Task<List<RecFileDto>> ListAsync(RecruitmentEntity entity, int entityId, bool ignoreFilters = false);

    /// <summary>Batch 3 (anonymization): removes the stored file from the disk and marks the row deleted. Caller saves.</summary>
    void Purge(RecruitmentFileModel file);
}

public static class RecFiles
{
    public static RecFileDto ToDto(RecruitmentFileModel f) => new()
    {
        Id = f.Id, Category = f.Category, FileName = f.FileName, ContentType = f.ContentType, SizeBytes = f.SizeBytes, UploadedAt = f.CreatedAt
    };
}

public class RecruitmentFileService : IRecruitmentFileService
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    };

    private readonly AppDbContext _db;
    private readonly RecruitmentFileOptions _options;

    public RecruitmentFileService(AppDbContext db, RecruitmentFileOptions options)
    {
        _db = db;
        _options = options;
    }

    public static string[] AllowedExtensions(RecruitmentFileCategory c) => c switch
    {
        RecruitmentFileCategory.Cv => new[] { ".pdf", ".doc", ".docx" },
        RecruitmentFileCategory.PlanAttachment or RecruitmentFileCategory.FinancialApproval => new[] { ".pdf", ".doc", ".docx", ".xlsx", ".jpg", ".jpeg", ".png" },
        _ => new[] { ".pdf", ".doc", ".docx", ".jpg", ".jpeg", ".png" },
    };

    public async Task<RecruitmentFileResult> SaveAsync(RecruitmentEntity entity, int entityId, RecruitmentFileCategory category,
        Stream content, string fileName, long length, int tenantId, int? userId, int? candidateId)
    {
        if (length <= 0) return new RecruitmentFileResult { Error = "The file is empty" };
        if (length > _options.MaxBytes) return new RecruitmentFileResult { Error = $"The file is larger than {_options.MaxBytes / 1024 / 1024} MB" };

        var safeName = Path.GetFileName(fileName ?? "").Trim();
        var ext = Path.GetExtension(safeName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions(category).Contains(ext))
            return new RecruitmentFileResult { Error = "File type not allowed. Allowed: " + string.Join(", ", AllowedExtensions(category)) };

        // read the first bytes to check the real type (a renamed .exe is refused)
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms);
        if (ms.Length > _options.MaxBytes) return new RecruitmentFileResult { Error = "The file is too large" };
        var bytes = ms.ToArray();
        if (!MatchesSignature(ext, bytes)) return new RecruitmentFileResult { Error = "The file content does not match its type" };

        var relative = Path.Combine(tenantId.ToString(), entity.ToString(), DateTime.UtcNow.ToString("yyyyMM"), Guid.NewGuid().ToString("N") + ext);
        var full = Path.Combine(_options.RootFolder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await File.WriteAllBytesAsync(full, bytes);

        if (safeName.Length > 255) safeName = safeName[^255..];
        var row = new RecruitmentFileModel
        {
            Entity = entity,
            EntityId = entityId,
            Category = category,
            FileName = safeName,
            StoredPath = relative.Replace('\\', '/'),
            ContentType = ContentTypes[ext],
            SizeBytes = bytes.LongLength,
            UploadedByCandidateId = candidateId,
            TenantId = tenantId,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.RecruitmentFiles.Add(row);
        return new RecruitmentFileResult { File = row };
    }

    public void Purge(RecruitmentFileModel file)
    {
        var root = Path.GetFullPath(_options.RootFolder);
        var full = Path.GetFullPath(Path.Combine(root, file.StoredPath));
        if (full.StartsWith(root, StringComparison.Ordinal) && File.Exists(full)) File.Delete(full);
        file.IsDeleted = true;
        file.FileName = "removed" + Path.GetExtension(file.FileName);
        file.UpdatedAt = DateTime.UtcNow;
    }

    public Task<(RecruitmentFileModel File, Stream Content)?> OpenAsync(RecruitmentFileModel file)
    {
        var root = Path.GetFullPath(_options.RootFolder);
        var full = Path.GetFullPath(Path.Combine(root, file.StoredPath));
        if (!full.StartsWith(root, StringComparison.Ordinal) || !File.Exists(full))
            return Task.FromResult<(RecruitmentFileModel, Stream)?>(null);
        Stream s = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<(RecruitmentFileModel, Stream)?>((file, s));
    }

    public async Task<List<RecFileDto>> ListAsync(RecruitmentEntity entity, int entityId, bool ignoreFilters = false)
    {
        var q = ignoreFilters ? _db.RecruitmentFiles.IgnoreQueryFilters() : _db.RecruitmentFiles.AsQueryable();
        var rows = await q.Where(f => f.Entity == entity && f.EntityId == entityId && !f.IsDeleted).OrderByDescending(f => f.Id).ToListAsync();
        return rows.Select(RecFiles.ToDto).ToList();
    }

    public static bool MatchesSignature(string ext, byte[] b)
    {
        static bool Starts(byte[] b, params byte[] sig) => b.Length >= sig.Length && sig.Select((x, i) => b[i] == x).All(v => v);
        return ext switch
        {
            ".pdf" => Starts(b, 0x25, 0x50, 0x44, 0x46),                     // %PDF
            ".docx" or ".xlsx" => Starts(b, 0x50, 0x4B, 0x03, 0x04),          // zip
            ".doc" => Starts(b, 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1),
            ".jpg" or ".jpeg" => Starts(b, 0xFF, 0xD8, 0xFF),
            ".png" => Starts(b, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A),
            _ => false
        };
    }
}

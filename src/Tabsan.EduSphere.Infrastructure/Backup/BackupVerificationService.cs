using Tabsan.EduSphere.Application.DTOs.Backup;
using Tabsan.EduSphere.Application.Interfaces;
using Tabsan.EduSphere.Domain.Backup;
using Tabsan.EduSphere.Domain.Interfaces;

namespace Tabsan.EduSphere.Infrastructure.Backup;

/// <summary>Phase 8: the record of backup checks and restore tests (append-only).</summary>
public sealed class BackupVerificationService(IBackupVerificationRepository repo, IBackupLogRepository backups) : IBackupVerificationService
{
    public async Task<IList<BackupVerificationItemDto>> GetAllAsync(CancellationToken ct = default) => (await repo.GetAllAsync(ct)).Select(ToDto).ToList();

    public async Task<IList<BackupVerificationItemDto>> GetByBackupLogIdAsync(Guid backupLogId, CancellationToken ct = default)
        => (await repo.GetByBackupLogIdAsync(backupLogId, ct)).Select(ToDto).ToList();

    public async Task<BackupVerificationItemDto> CreateAsync(CreateVerificationRequest request, CancellationToken ct = default)
    {
        if (await backups.GetByIdAsync(request.BackupLogId, ct) is null) throw new KeyNotFoundException("Backup record not found.");
        var entry = new BackupVerificationLog(request.BackupLogId, request.VerificationType, DateTime.UtcNow, request.IsSuccessful,
            request.VerifiedBy, request.DurationSeconds, request.Issues, request.VerifiedChecksum);
        await repo.AddAsync(entry, ct);
        await repo.SaveChangesAsync(ct);
        return ToDto(entry);
    }

    private static BackupVerificationItemDto ToDto(BackupVerificationLog v) => new()
    {
        Id = v.Id, BackupLogId = v.BackupLogId, VerificationType = v.VerificationType, VerifiedAt = v.VerifiedAt, VerifiedBy = v.VerifiedBy,
        IsSuccessful = v.IsSuccessful, DurationSeconds = v.DurationSeconds, Issues = v.Issues, VerifiedChecksum = v.VerifiedChecksum
    };
}

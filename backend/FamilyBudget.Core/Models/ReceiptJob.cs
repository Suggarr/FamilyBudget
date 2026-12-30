using FamilyBudget.Core.Enums;

namespace FamilyBudget.Core.Models;

public sealed record ReceiptJob(
    Guid Id,
    Guid UserId,
    Guid FamilyId,
    long? ChatId = null,
    string? FileId = null,
    long? FileSize = null)
{
    public const int QueueCapacity = 10;
    public ReceiptJobStatus Status { get; init; } = ReceiptJobStatus.Pending;
    public Guid? ReceiptId { get; init; }
    public ReceiptError? Error { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}

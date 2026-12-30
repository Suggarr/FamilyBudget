using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Interfaces;

public interface IReceiptJobService
{
    Task<Result<ReceiptJobDto, ReceiptError>> UploadAsync(Guid accountId, Stream image, long size, CancellationToken ct);
    Task<bool> EnqueueTelegramAsync(Guid userId, Guid familyId, long chatId, string fileId, long? size, CancellationToken ct);
    Task<ReceiptJobDto?> GetAsync(Guid accountId, Guid jobId, CancellationToken ct);
    Task ProcessAsync(Guid jobId, CancellationToken ct);
}

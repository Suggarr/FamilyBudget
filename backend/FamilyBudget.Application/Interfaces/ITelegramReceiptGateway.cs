using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Application.Exceptions;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Interfaces;

public interface ITelegramReceiptGateway
{
    Task<Result<byte[], ReceiptError>> DownloadAsync(string fileId, long? size, CancellationToken ct);
    Task SendReceiptAsync(long chatId, ReceiptDto receipt, CancellationToken ct);
    Task SendFailureAsync(long chatId, ReceiptError error, ReceiptAmountsValidationException? details, CancellationToken ct);
}

using FamilyBudget.Application.Dtos.Receipts;

namespace FamilyBudget.Application.Interfaces;

public interface IReceiptNotifier
{
    Task NotifyJobUpdatedAsync(Guid accountId, ReceiptJobDto job,
        CancellationToken ct = default);
}
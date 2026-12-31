using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Core.Interfaces;

public interface IReceiptJobRepository
{
    Task<bool> TryAddAsync(ReceiptJob job, CancellationToken ct);
    Task<ReceiptJob?> GetForUserAsync(Guid id, Guid userId, CancellationToken ct);
    Task<List<Guid>> RecoverAsync(CancellationToken ct);
    Task<ReceiptJob?> TryStartAsync(Guid id, CancellationToken ct);
    Task<bool> TryCompleteAsync(Guid id, Receipt receipt, CancellationToken ct);
    Task<bool> TryFailAsync(Guid id, ReceiptError error, CancellationToken ct);
}

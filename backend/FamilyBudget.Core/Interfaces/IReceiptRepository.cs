using FamilyBudget.Core.Models;

namespace FamilyBudget.Core.Interfaces;

public interface IReceiptRepository
{
    Task<Guid> AddAsync(Receipt receipt);
    Task<Receipt?> GetByIdAsync(Guid id);
    Task<List<Receipt>> GetByFamilyIdAsync(Guid familyId);
    Task<(List<Receipt> Items, int TotalCount)> GetPageByFamilyIdAsync(Guid familyId,
        int page, int pageSize, CancellationToken ct = default);
    Task<Receipt?> GetByIdForFamilyAsync(Guid receiptId, Guid familyId, CancellationToken ct = default);
    Task UpdateAsync(Receipt receipt);
}

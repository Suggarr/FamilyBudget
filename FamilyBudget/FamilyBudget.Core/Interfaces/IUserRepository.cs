using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Core.Interfaces;

public interface IUserRepository
{
    Task<List<User>> GetByFamilyIdAsync(Guid familyId, CancellationToken ct = default);
    
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    
    Task<User?> GetByExternalLoginAsync(ExternalLoginProvider provider, string providerSubject, CancellationToken ct = default);
    
    Task<List<User>> GetActiveByFamilyIdAsync(Guid familyId, CancellationToken ct = default);
    
    Task<bool> TryLeaveFamilyAsync(Guid userId,
        Guid familyId,
        CancellationToken ct = default);
    
    Task<bool> TrySetBalanceAsync(
        Guid accountId,
        decimal currentBalance,
        decimal newBalance,
        CancellationToken ct = default);
    
    Task UpdateAsync(User user);
}

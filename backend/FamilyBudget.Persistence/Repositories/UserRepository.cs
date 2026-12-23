using AutoMapper;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FamilyBudget.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;

    public UserRepository(ApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<User?> GetByExternalLoginAsync(ExternalLoginProvider provider, string providerSubject, CancellationToken ct = default)
    {
        var userEntity = await _context.Users
            .AsNoTracking()
            .Where(user => user.Account.DisabledAtUtc == null)
            .Where(user => user.Account.ExternalLogins.Any(login =>
                login.Provider == provider &&
                login.ProviderSubject == providerSubject))
            .SingleOrDefaultAsync(ct);

        return userEntity is null ? null : _mapper.Map<User>(userEntity);
    }

    public async Task<List<User>> GetByFamilyIdAsync(Guid familyId, CancellationToken ct = default)
    {
        var userEntities = await _context.Users
            .AsNoTracking()
            .Where(user => user.FamilyId == familyId)
            .ToListAsync(ct);

        return _mapper.Map<List<User>>(userEntities);
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _context.Users
            .AsNoTracking()
            .Where(user => user.Account.DisabledAtUtc == null)
            .Where(user => user.Id == id)
            .SingleOrDefaultAsync(ct);

        return entity is null ? null : _mapper.Map<User>(entity);
    }

    public async Task<List<User>> GetActiveByFamilyIdAsync(Guid familyId, CancellationToken ct = default)
    {
        var entities = await _context.Users
            .AsNoTracking()
            .Where(u => u.FamilyId == familyId &&
                        u.Account.DisabledAtUtc == null)
            .ToListAsync(ct);

        return _mapper.Map<List<User>>(entities);
    }

    public async Task<bool> TryLeaveFamilyAsync(Guid userId,
        Guid familyId, 
        CancellationToken ct = default)
    {
        var affectedRows = await _context.Users
            .Where(u => u.Id == userId &&
                        u.FamilyId == familyId &&
                        u.Account.DisabledAtUtc == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.FamilyId, (Guid?)null), ct);

        return affectedRows == 1;
    }

    public async Task<bool> TrySetBalanceAsync(
        Guid accountId,
        decimal currentBalance,
        decimal newBalance,
        CancellationToken ct = default)
    {
        var affectedRows = await _context.Users
            .Where(u => u.Id == accountId &&
                        u.Balance == currentBalance &&
                        u.Account.DisabledAtUtc == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.Balance, newBalance), 
                ct);

        return affectedRows == 1;
    }
    public Task UpdateAsync(User user) =>
        _context.Users
            .Where(entity => entity.Id == user.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(entity => entity.Name, user.Name)
                .SetProperty(entity => entity.FamilyId, user.FamilyId)
                .SetProperty(entity => entity.Balance, user.Balance));
}

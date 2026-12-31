using AutoMapper;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;
using FamilyBudget.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace FamilyBudget.Persistence.Repositories;

public sealed class ReceiptJobRepository(ApplicationDbContext context, IMapper mapper) : IReceiptJobRepository
{
    public async Task<bool> TryAddAsync(ReceiptJob job, CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        // Serialize admission only, never the upload or recognition itself.
        await context.Database.ExecuteSqlRawAsync("LOCK TABLE \"ReceiptJobs\" IN SHARE ROW EXCLUSIVE MODE", ct);
        if (await context.ReceiptJobs.CountAsync(j => j.Status == ReceiptJobStatus.Pending, ct)
            >= ReceiptJob.QueueCapacity)
            return false;

        context.ReceiptJobs.Add(job);
        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public Task<ReceiptJob?> GetForUserAsync(Guid id, Guid userId, CancellationToken ct) =>
        context.ReceiptJobs.AsNoTracking()
            .SingleOrDefaultAsync(j => j.Id == id && j.UserId == userId, ct);

    public async Task<List<Guid>> RecoverAsync(CancellationToken ct)
    {
        // The application hosts one reader. On restart there is no previous worker left.
        await context.ReceiptJobs.Where(j => j.Status == ReceiptJobStatus.Processing)
            .ExecuteUpdateAsync(set => set.SetProperty(j => j.Status, ReceiptJobStatus.Pending), ct);

        return await context.ReceiptJobs.AsNoTracking()
            .Where(j => j.Status == ReceiptJobStatus.Pending)
            .OrderBy(j => j.CreatedAtUtc).Select(j => j.Id).ToListAsync(ct);
    }

    public async Task<ReceiptJob?> TryStartAsync(Guid id, CancellationToken ct)
    {
        var claimed = await context.ReceiptJobs
            .Where(j => j.Id == id && j.Status == ReceiptJobStatus.Pending)
            .ExecuteUpdateAsync(set => set.SetProperty(j => j.Status, ReceiptJobStatus.Processing), ct);

        return claimed == 0 ? null : await context.ReceiptJobs.AsNoTracking().SingleAsync(j => j.Id == id, ct);
    }

    public async Task<bool> TryCompleteAsync(Guid id, Receipt receipt, CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        var updated = await context.ReceiptJobs
            .Where(j => j.Id == id && j.Status == ReceiptJobStatus.Processing &&
                context.Users.Any(u => u.Id == j.UserId && u.FamilyId == j.FamilyId && u.Account.DisabledAtUtc == null))
            .ExecuteUpdateAsync(set => set
                .SetProperty(j => j.Status, ReceiptJobStatus.Completed)
                .SetProperty(j => j.ReceiptId, receipt.Id)
                .SetProperty(j => j.FileId, (string?)null)
                .SetProperty(j => j.ChatId, (long?)null), ct);
        if (updated == 0)
            return false;

        context.Receipts.Add(mapper.Map<ReceiptEntity>(receipt));
        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public async Task<bool> TryFailAsync(Guid id, ReceiptError error, CancellationToken ct)
    {
        var updated = await context.ReceiptJobs
            .Where(j => j.Id == id && j.Status == ReceiptJobStatus.Processing)
            .ExecuteUpdateAsync(set => set
                .SetProperty(j => j.Status, ReceiptJobStatus.Failed)
                .SetProperty(j => j.Error, error)
                .SetProperty(j => j.FileId, (string?)null)
                .SetProperty(j => j.ChatId, (long?)null), ct);

        return updated == 1;
    }
}

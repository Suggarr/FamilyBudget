using AutoMapper;
using FamilyBudget.Core.Constants;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;
using FamilyBudget.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace FamilyBudget.Persistence.Repositories;

public class FinanceWriter : IFinanceWriter
{
    private readonly ApplicationDbContext _context;
    private readonly IMapper _mapper;

    public FinanceWriter(ApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public Task<bool> TryAddIncomeAsync(Income income, CancellationToken ct = default) =>
        TrySaveCreditAsync(
            () => _context.Incomes.Add(_mapper.Map<IncomeEntity>(income)),
            income.UserId,
            income.FamilyId,
            income.Amount,
            ct);

    public async Task<bool> TryDeleteIncomeAsync(Income income, CancellationToken ct = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var deletedRows = await _context.Incomes
                .Where(i => i.Id == income.Id &&
                            i.UserId == income.UserId &&
                            i.FamilyId == income.FamilyId &&
                            i.Amount == income.Amount)
                .ExecuteDeleteAsync(ct);


            if (deletedRows != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            var updatedRows = await _context.Users
                .Where(u => u.Id == income.UserId &&
                            u.FamilyId == income.FamilyId &&
                            u.Account.DisabledAtUtc == null &&
                            u.Balance >= income.Amount)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.Balance,
                        u => u.Balance - income.Amount), ct);

            if (updatedRows != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public Task<bool> TryAddExpenseAsync(Expense expense, CancellationToken ct = default) =>
        TrySaveDebitAsync(
            () => _context.Expenses.Add(
                _mapper.Map<ExpenseEntity>(expense)),
            expense.UserId, 
            expense.Amount, 
            expense.FamilyId, 
            ct);

    public async Task<bool> TryDeleteExpenseAsync(Expense expense, CancellationToken ct = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var deletedRows = await _context.Expenses
                .Where(e => e.Id == expense.Id &&
                            e.UserId == expense.UserId &&
                            e.FamilyId == expense.FamilyId &&
                            e.Amount == expense.Amount)
                .ExecuteDeleteAsync(ct);


            if (deletedRows != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            var updatedRows = await _context.Users
                .Where(u => u.Id == expense.UserId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.Balance, 
                        u => u.Balance + expense.Amount), ct);
            
            if (updatedRows != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }
            
            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> TryUpdateExpenseAsync(Expense originalExpense, Expense updatedExpense,
        CancellationToken ct = default)
    {
        var difference = updatedExpense.Amount - originalExpense.Amount;
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var updatedRows = await _context.Expenses
                .Where(e => e.Id == originalExpense.Id &&
                            e.UserId == originalExpense.UserId &&
                            e.FamilyId == originalExpense.FamilyId &&
                            e.Amount == originalExpense.Amount &&
                            e.Category ==  originalExpense.Category &&
                            e.Description ==  originalExpense.Description &&
                            e.Date == originalExpense.Date)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(e => e.Amount, updatedExpense.Amount)
                    .SetProperty(e => e.Description, updatedExpense.Description)
                    .SetProperty(e => e.Category, updatedExpense.Category)
                    .SetProperty(e => e.Date, updatedExpense.Date), ct);

            if (updatedRows != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            if (difference != 0)
            {
                var updatedBalances = await _context.Users
                    .Where(u => u.Id == originalExpense.UserId &&
                                (difference < 0 || u.Balance >= difference))
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(u => u.Balance,
                            u => u.Balance - difference), ct);

                if (updatedBalances != 1)
                {
                    await transaction.RollbackAsync();
                    return false;
                }
            }

            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> TryUpdateIncomeAsync(Income originalIncome, Income updatedIncome,
        CancellationToken ct = default)
    {
        var difference = updatedIncome.Amount - originalIncome.Amount;
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var updatedRows = await _context.Incomes
                .Where(i => i.Id == originalIncome.Id &&
                            i.User.FamilyId ==  originalIncome.FamilyId &&
                            i.User.Account.DisabledAtUtc == null &&
                            i.UserId == originalIncome.UserId &&
                            i.FamilyId == originalIncome.FamilyId &&
                            i.Amount == originalIncome.Amount &&
                            i.Source ==  originalIncome.Source &&
                            i.Date == originalIncome.Date)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(e => e.Amount, updatedIncome.Amount)
                    .SetProperty(e => e.Source, updatedIncome.Source)
                    .SetProperty(e => e.Date, updatedIncome.Date), ct);

            if (updatedRows != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            if (difference != 0)
            {
                var updatedBalances = await _context.Users
                    .Where(u => u.Id == originalIncome.UserId &&
                                u.FamilyId ==  originalIncome.FamilyId &&
                                u.Account.DisabledAtUtc == null &&
                                (difference > 0 || u.Balance >= -difference))
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(u => u.Balance,
                            u => u.Balance + difference), ct);

                if (updatedBalances != 1)
                {
                    await transaction.RollbackAsync();
                    return false;
                }
            }

            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> TryConfirmReceiptAsync(Guid receiptId, Expense expense, CancellationToken ct = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var updatedBalances = await _context.Users
                .Where(u => u.Id == expense.UserId &&
                            u.FamilyId == expense.FamilyId &&
                            u.Account.DisabledAtUtc == null &&
                            u.Balance >= expense.Amount)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.Balance,
                        u => u.Balance - expense.Amount), ct);

            if (updatedBalances != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            _context.Expenses.Add(_mapper.Map<ExpenseEntity>(expense));
            await _context.SaveChangesAsync(ct);

            var updatedRows = await _context.Receipts
                .Where(r => r.Id == receiptId &&
                            r.UserId == expense.UserId &&
                            r.FamilyId == expense.FamilyId &&
                            r.Status == ReceiptStatus.Parsed &&
                            r.TotalAmount == expense.Amount)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Status, ReceiptStatus.Confirmed)
                    .SetProperty(r => r.ExpenseId, expense.Id),
                    ct);

            if (updatedRows != 1)
            {
                await transaction.RollbackAsync();
                _context.ChangeTracker.Clear();
                return false;
            }
            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            throw;
        }
    }

    public Task AddSavingsContributionAsync(SavingsContribution contribution, User updatedUser) =>
        SaveDebitAsync(() => _context.SavingsContributions.Add(_mapper.Map<SavingsContributionEntity>(contribution)), updatedUser.Id, contribution.Amount);

    public async Task AddSavingsWithdrawalAsync(SavingsWithdrawal withdrawal, User updatedUser)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var lockedFamily = await _context.Families
                .FromSqlInterpolated($"SELECT * FROM \"Families\" WHERE \"Id\" = {withdrawal.FamilyId} FOR UPDATE")
                .AsNoTracking()
                .ToListAsync();

            if (lockedFamily.Count != 1)
                throw new InvalidOperationException("Family not found.");

            var totalContributions = await _context.SavingsContributions
                .Where(c => c.FamilyId == withdrawal.FamilyId)
                .SumAsync(c => c.Amount);
            var totalWithdrawals = await _context.SavingsWithdrawals
                .Where(w => w.FamilyId == withdrawal.FamilyId)
                .SumAsync(w => w.Amount);

            if (totalContributions - totalWithdrawals < withdrawal.Amount)
                throw new InvalidOperationException("Insufficient savings.");

            var changedUsers = await _context.Users
                .Where(u => u.Id == updatedUser.Id && u.FamilyId == withdrawal.FamilyId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.Balance, u => u.Balance + withdrawal.Amount));

            if (changedUsers != 1)
                throw new InvalidOperationException("User does not belong to this family.");

            await _context.SavingsWithdrawals.AddAsync(_mapper.Map<SavingsWithdrawalEntity>(withdrawal));
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task<bool> TrySaveCreditAsync(
        Action change,
        Guid userId,
        Guid familyId,
        decimal amount,
        CancellationToken ct)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var changedRows = await _context.Users
                .Where(u => u.Id == userId &&
                            u.FamilyId == familyId &&
                            u.Account.DisabledAtUtc == null &&
                            u.Balance <= FinanceConstants.MAX_AMOUNT - amount)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(u => u.Balance, u => u.Balance + amount), ct);

            if (changedRows != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            change();
            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task SaveDebitAsync(Action change, Guid userId, decimal amount)
    {
        var saved = await TrySaveDebitAsync(change, userId, amount);
        if (!saved)
        {
            throw new InvalidOperationException("Insufficient funds.");
        }
    }

    private async Task<bool> TrySaveDebitAsync(
        Action change,
        Guid userId,
        decimal amount,
        Guid? familyId = null,
        CancellationToken ct = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var changedRows = await _context.Users
                .Where(u => u.Id == userId &&
                            u.Account.DisabledAtUtc == null &&
                            u.Balance >= amount &&
                            (familyId == null || u.FamilyId == familyId))
                .ExecuteUpdateAsync(setters => setters
                        .SetProperty(u => u.Balance, u => u.Balance - amount),
                    ct);

            if (changedRows != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            change();

            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            _context.ChangeTracker.Clear();
            throw;
        }
    }

}

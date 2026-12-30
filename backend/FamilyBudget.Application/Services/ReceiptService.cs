using AutoMapper;
using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Application.Services;

public class ReceiptService : IReceiptService
{
    private readonly IReceiptRepository _receiptRepository;
    private readonly IUserRepository _userRepository;
    private readonly IFinanceWriter  _financeWriter;
    private readonly IMapper _mapper;

    public ReceiptService(IReceiptRepository receiptRepository,
        IUserRepository userRepository, IFinanceWriter financeWriter, IMapper mapper)
    {
        _receiptRepository = receiptRepository;
        _userRepository = userRepository;
        _financeWriter = financeWriter;
        _mapper = mapper;
    }

    public async Task<Result<ReceiptDto, ReceiptError>> GetByIdAsync(Guid accountId, Guid receiptId,
        CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(accountId, ct);

        return await GetByIdForUserAsync(user, receiptId, ct);
    }

    public async Task<Result<ReceiptDto, ReceiptError>> GetByIdByExternalLoginAsync(
        ExternalLoginProvider provider,
        string providerSubject,
        Guid receiptId,
        CancellationToken ct = default)
    {
        var user = await _userRepository
            .GetByExternalLoginAsync(provider, providerSubject, ct);

        return await GetByIdForUserAsync(user, receiptId, ct);
    }

    public async Task<List<ReceiptDto>> GetByFamilyAsync(Guid familyId)
    {
        var receipts = await _receiptRepository.GetByFamilyIdAsync(familyId);
        return _mapper.Map<List<ReceiptDto>>(receipts);
    }

    public async Task<Result<PagedResult<ReceiptDto>, ReceiptError>> GetPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(accountId, ct);

        return await GetPageForUserAsync(user, page, pageSize, ct);
    }

    public async Task<Result<PagedResult<ReceiptDto>, ReceiptError>> GetPageByExternalLoginAsync(
        ExternalLoginProvider provider,
        string providerSubject,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var user = await _userRepository
            .GetByExternalLoginAsync(provider, providerSubject, ct);

        return await GetPageForUserAsync(user, page, pageSize, ct);
    }

    public async Task RejectAsync(Guid receiptId)
    {
        var receipt = await _receiptRepository.GetByIdAsync(receiptId)
            ?? throw new InvalidOperationException("Receipt not found.");
        var result = receipt.Reject();
        if (result.IsFailure)
            throw new InvalidOperationException(result.Error);

        await _receiptRepository.UpdateAsync(receipt);
    }

    public async Task<Result<Guid, ReceiptError>> ConfirmAsync(Guid accountId,
        Guid receiptId, ExpenseCategory expenseCategory,
        CancellationToken ct = default)
    {
        var user = await _userRepository.GetByIdAsync(accountId, ct);
        return await ConfirmForUserAsync(user, receiptId, expenseCategory, ct);
    }

    public async Task<Result<Guid, ReceiptError>> ConfirmByExternalLoginAsync(
        ExternalLoginProvider provider, string providerSubject, Guid receiptId,
        ExpenseCategory expenseCategory, CancellationToken ct = default)
    {
        var user = await _userRepository.GetByExternalLoginAsync(provider, providerSubject, ct);
        return await ConfirmForUserAsync(user, receiptId, expenseCategory, ct);
    }

    private static string BuildExpenseDescription(Receipt receipt)
    {
        var merchant = string.IsNullOrWhiteSpace(receipt.MerchantName) ? "Чек" : receipt.MerchantName.Trim();
        var itemNames = string.Join(", ", receipt.Items.Take(3).Select(item => item.Name));
        var suffix = receipt.Items.Count > 3 ? ", …" : string.Empty;
        var description = string.IsNullOrWhiteSpace(itemNames)
            ? $"Чек: {merchant}"
            : $"Чек: {merchant} — {itemNames}{suffix}";

        return description.Length <= Expense.MAX_DESCRIPTION_LENGTH
            ? description
            : description[..Expense.MAX_DESCRIPTION_LENGTH];
    }

    private async Task<Result<PagedResult<ReceiptDto>, ReceiptError>> GetPageForUserAsync(
        User? user,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        if (user is null)
        {
            return ReceiptError.UserNotFound;
        }

        if (user.FamilyId is null)
        {
            return ReceiptError.UserNotInFamily;
        }

        var pageReceipts = await _receiptRepository.GetPageByFamilyIdAsync(user.FamilyId.Value, page, pageSize, ct);

        var receiptsDto = _mapper.Map<List<ReceiptDto>>(pageReceipts.Items);

        return new PagedResult<ReceiptDto>(
            receiptsDto,
            page,
            pageSize,
            pageReceipts.TotalCount);
    }

    private async Task<Result<ReceiptDto, ReceiptError>> GetByIdForUserAsync(User? user, Guid receiptId,
        CancellationToken ct = default)
    {
        if (user is null)
        {
            return ReceiptError.UserNotFound;
        }

        if (user.FamilyId is null)
        {
            return ReceiptError.UserNotInFamily;
        }

        var receipt = await _receiptRepository.GetByIdForFamilyAsync(receiptId, user.FamilyId.Value, ct);
        if (receipt is null)
        {
            return ReceiptError.ReceiptNotFound;
        }

        return _mapper.Map<ReceiptDto>(receipt);
    }

    private async Task<Result<Guid, ReceiptError>> ConfirmForUserAsync(User? user, Guid receiptId,
        ExpenseCategory expenseCategory, CancellationToken ct = default)
    {
        if (user is null)
        {
            return ReceiptError.UserNotFound;
        }

        if (user.FamilyId is null)
        {
            return ReceiptError.UserNotInFamily;
        }

        var receipt = await _receiptRepository
            .GetByIdForFamilyAsync(receiptId, user.FamilyId.Value, ct);

        if (receipt is null || receipt.UserId != user.Id)
        {
            return ReceiptError.ReceiptNotFound;
        }

        var expenseResult = Expense.Create(
            Guid.NewGuid(),
            user.FamilyId.Value,
            user.Id,
            expenseCategory,
            receipt.TotalAmount,
            BuildExpenseDescription(receipt),
            receipt.PurchasedAt);

        if (expenseResult.IsFailure)
        {
            return expenseResult.Error switch
            {
                ExpenseError.InvalidCategory =>
                    ReceiptError.InvalidCategory,

                _ => ReceiptError.InvalidExpense
            };
        }

        var expense = expenseResult.Value;

        var confirm = receipt.Confirm(expense.Id);
        if (confirm.IsFailure)
        {
            return ReceiptError.ReceiptConflict;
        }

        var debit = user.Debit(expense.Amount);
        if (debit.IsFailure)
        {
            return ReceiptError.NotEnoughFunds;
        }

        var result = await _financeWriter.TryConfirmReceiptAsync(receiptId, expense, ct);
        return result ?  expense.Id : ReceiptError.ReceiptConflict;
    }
}

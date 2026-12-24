using AutoMapper;
using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Expenses;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Application.Exceptions;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Application.Services;

public class ReceiptService : IReceiptService
{
    private readonly IReceiptParser _receiptParser;
    private readonly IReceiptRepository _receiptRepository;
    private readonly IUserRepository _userRepository;
    private readonly IExpenseService _expenseService;
    private readonly IMapper _mapper;

    public ReceiptService(IReceiptParser receiptParser, IReceiptRepository receiptRepository,
        IUserRepository userRepository, IExpenseService expenseService, IMapper mapper)
    {
        _receiptParser = receiptParser;
        _receiptRepository = receiptRepository;
        _userRepository = userRepository;
        _expenseService = expenseService;
        _mapper = mapper;
    }

    public async Task<ReceiptDto> ParseAndSaveAsync(CreateReceiptDto dto, CancellationToken cancellationToken = default)
    {
        var parsed = await _receiptParser.ParseAsync(dto.ImageBytes, dto.MediaType, cancellationToken);
        var items = new List<ReceiptItem>();

        foreach (var parsedItem in parsed.Items)
        {
            if (Math.Abs(parsedItem.Quantity * parsedItem.UnitPrice - parsedItem.DiscountAmount - parsedItem.TotalAmount) > 0.1m)
            {
                throw new ReceiptAmountsValidationException(
                    $"Не сошлась сумма позиции «{parsedItem.Name}».",
                    parsed);
            }

            var itemResult = ReceiptItem.Create(
                Guid.NewGuid(),
                parsedItem.Name,
                parsedItem.Quantity,
                parsedItem.UnitPrice,
                parsedItem.DiscountAmount,
                parsedItem.TotalAmount);

            if (itemResult.IsFailure)
                throw new InvalidOperationException(itemResult.Error);

            items.Add(itemResult.Value);
        }

        var itemsTotal = items.Sum(item => item.TotalAmount);
        if (Math.Abs(itemsTotal - parsed.TotalAmount) > 0.1m &&
            Math.Abs(itemsTotal - parsed.Subtotal) > 0.1m)
        {
            throw new ReceiptAmountsValidationException(
                "Сумма распознанных позиций не совпала с итогами чека.",
                parsed);
        }

        var receiptResult = Receipt.Create(
            Guid.NewGuid(),
            dto.FamilyId,
            dto.UserId,
            parsed.MerchantName,
            parsed.PurchasedAt,
            parsed.Subtotal,
            parsed.DiscountAmount,
            parsed.TaxAmount,
            parsed.TotalAmount,
            parsed.Currency,
            dto.SourceFileId,
            parsed.RawResponse,
            items);

        if (receiptResult.IsFailure)
            throw new InvalidOperationException(receiptResult.Error);

        await _receiptRepository.AddAsync(receiptResult.Value);
        return _mapper.Map<ReceiptDto>(receiptResult.Value);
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

    public async Task<Result<Guid, ExpenseError>> ConfirmAndCreateExpenseAsync(Guid receiptId, ExpenseCategory category)
    {
        var receipt = await _receiptRepository.GetByIdAsync(receiptId)
            ?? throw new InvalidOperationException("Receipt not found.");

        if (receipt.Status != ReceiptStatus.Parsed)
            throw new InvalidOperationException("Only parsed receipts can be confirmed.");

        var request = new ExpenseRequest
        {
            Category = category,
            Amount = receipt.TotalAmount,
            Description = BuildExpenseDescription(receipt),
            Date = receipt.PurchasedAt,
        };

        var expenseIdResult = await _expenseService.AddAsync(
            receipt.UserId,
            request,
            expectedFamilyId: receipt.FamilyId);

        if (expenseIdResult.IsFailure)
        {
            return expenseIdResult.Error;
        }

        var expenseId = expenseIdResult.Value;

        var result = receipt.Confirm(expenseId);
        if (result.IsFailure)
            throw new InvalidOperationException(result.Error);

        await _receiptRepository.UpdateAsync(receipt);
        return expenseId;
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
}

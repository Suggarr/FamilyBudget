using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Interfaces;

public interface IReceiptService
{
    Task<Result<ReceiptDto, ReceiptError>> GetByIdAsync(Guid accountId, Guid receiptId,
        CancellationToken ct = default);
    Task<Result<ReceiptDto, ReceiptError>> GetByIdByExternalLoginAsync(
        ExternalLoginProvider provider,
        string providerSubject,
        Guid receiptId,
        CancellationToken ct = default);
    Task<List<ReceiptDto>> GetByFamilyAsync(Guid familyId);
    Task<Result<PagedResult<ReceiptDto>, ReceiptError>> GetPageAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken ct = default);
    Task<Result<PagedResult<ReceiptDto>, ReceiptError>> GetPageByExternalLoginAsync(
        ExternalLoginProvider provider,
        string providerSubject,
        int page,
        int pageSize,
        CancellationToken ct = default);
    Task RejectAsync(Guid receiptId);
    Task<Result<Guid, ReceiptError>> ConfirmAsync(Guid accountId,
        Guid receiptId, ExpenseCategory expenseCategory,
        CancellationToken ct = default);
    Task<Result<Guid, ReceiptError>> ConfirmByExternalLoginAsync(
        ExternalLoginProvider provider, string providerSubject, Guid receiptId,
        ExpenseCategory expenseCategory, CancellationToken ct = default);
}

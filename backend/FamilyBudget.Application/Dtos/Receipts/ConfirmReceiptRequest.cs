using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Dtos.Receipts;

public record ConfirmReceiptRequest(ExpenseCategory Category);
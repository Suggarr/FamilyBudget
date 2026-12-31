namespace FamilyBudget.Application.Dtos.Receipts;

public sealed record ReceiptJobDto(Guid JobId, string Status, Guid? ReceiptId = null, string? Error = null);

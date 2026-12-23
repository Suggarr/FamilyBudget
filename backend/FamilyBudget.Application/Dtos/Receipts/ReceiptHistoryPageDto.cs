namespace FamilyBudget.Application.Dtos.Receipts;

public record ReceiptHistoryPageDto(
    IReadOnlyList<ReceiptDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

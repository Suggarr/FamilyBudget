namespace FamilyBudget.Application.Dtos.Histories;

public record FamilyHistoryPageDto(
    IReadOnlyList<FamilyOperationDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages
);
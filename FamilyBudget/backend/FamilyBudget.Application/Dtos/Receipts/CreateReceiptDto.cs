namespace FamilyBudget.Application.Dtos.Receipts;

public record CreateReceiptDto(
    Guid FamilyId,
    Guid UserId,
    string SourceFileId,
    byte[] ImageBytes,
    string MediaType);

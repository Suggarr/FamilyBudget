namespace FamilyBudget.Application.Interfaces;

public interface IReceiptImageStore
{
    Task SaveAsync(Guid id, Stream image, CancellationToken ct);
    Task<byte[]> ReadAsync(Guid id, CancellationToken ct);
    void Delete(Guid id);
}

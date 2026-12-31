using FamilyBudget.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace FamilyBudget.Infrastructure.Receipts;

internal sealed class ReceiptImageStore(ILogger<ReceiptImageStore> logger) : IReceiptImageStore
{
    private static readonly string DirectoryPath = Path.Combine(Path.GetTempPath(), "FamilyBudget", "receipts");

    private static string GetPath(Guid id) => Path.Combine(DirectoryPath, $"{id:N}.upload");

    public async Task SaveAsync(Guid id, Stream image, CancellationToken ct)
    {
        Directory.CreateDirectory(DirectoryPath);
        await using var file = new FileStream(GetPath(id), FileMode.CreateNew, FileAccess.Write,
            FileShare.None, 81920, FileOptions.Asynchronous);
        await image.CopyToAsync(file, ct);
    }

    public Task<byte[]> ReadAsync(Guid id, CancellationToken ct) => File.ReadAllBytesAsync(GetPath(id), ct);

    public void Delete(Guid id)
    {
        try
        {
            File.Delete(GetPath(id));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Cannot delete temporary image for receipt job {JobId}", id);
        }
    }
}

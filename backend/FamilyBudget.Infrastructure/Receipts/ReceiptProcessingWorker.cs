using System.Threading.Channels;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FamilyBudget.Infrastructure.Receipts;

internal sealed class ReceiptProcessingWorker(
    ChannelReader<Guid> queue,
    IServiceScopeFactory scopes,
    ILogger<ReceiptProcessingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Recover on startup, after a failure, or when the channel drains.
                // A crash between the database commit and TryWrite cannot lose a job.
                List<Guid> pending;
                await using (var scope = scopes.CreateAsyncScope())
                {
                    var jobs = scope.ServiceProvider.GetRequiredService<IReceiptJobRepository>();
                    pending = await jobs.RecoverAsync(stoppingToken);
                }

                foreach (var id in pending)
                    await ProcessAsync(id, stoppingToken);

                if (!await queue.WaitToReadAsync(stoppingToken))
                    break;

                while (queue.TryRead(out var id))
                    await ProcessAsync(id, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Receipt worker failed; retrying in 5 seconds");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ProcessAsync(Guid id, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<IReceiptJobService>();
        await service.ProcessAsync(id, ct);
    }
}

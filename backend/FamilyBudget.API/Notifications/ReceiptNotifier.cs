using FamilyBudget.API.Hubs;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace FamilyBudget.API.Notifications;

public class ReceiptNotifier : IReceiptNotifier
{
    private readonly IHubContext<ReceiptHub> _hubContext;
    public ReceiptNotifier(IHubContext<ReceiptHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task NotifyJobUpdatedAsync(Guid accountId, ReceiptJobDto job,
        CancellationToken ct = default)
    {
        await _hubContext.Clients.User(accountId.ToString())
            .SendAsync("ReceiptJobUpdated", job, ct);
    }

}
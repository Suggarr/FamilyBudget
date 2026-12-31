using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FamilyBudget.API.Hubs;

[Authorize]
public sealed class ReceiptHub : Hub
{
    private readonly ILogger<ReceiptHub> _logger;
    public ReceiptHub(ILogger<ReceiptHub> logger)
    {
        _logger = logger;
    }

    public override Task OnConnectedAsync()
    {
        _logger.LogInformation($"Connected: {Context.ConnectionId} {Context.UserIdentifier}");
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (exception is not null)
        {
            _logger.LogWarning(exception,
                $"Disconnected: {Context.ConnectionId} {Context.UserIdentifier}");
        }
        else
        {
            _logger.LogInformation($"Disconnected: {Context.ConnectionId} {Context.UserIdentifier}");
        }
        return base.OnDisconnectedAsync(exception);
    }
}
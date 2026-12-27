// Services/StockPriceBroadcastConsumer.cs
using MassTransit;
using Microsoft.AspNetCore.SignalR;
using StockTrackerApp.Contracts;
using StockTrackerApp.Hubs;

namespace StockTrackerApp.Services;

public class StockPriceBroadcastConsumer : IConsumer<StockPriceUpdate>
{
    private readonly IPollingControl _pollingControl;
    private readonly IHubContext<StockHub> _hub;
    private readonly ILogger<StockPriceBroadcastConsumer> _logger;

    // public StockPriceBroadcastConsumer(
    //     IHubContext<StockHub> hub,
    //     ILogger<StockPriceBroadcastConsumer> logger)
    // {
    //     _hub = hub;
    //     _logger = logger;
    // }

    public StockPriceBroadcastConsumer(IHubContext<StockHub> hub, IPollingControl pollingControl, ILogger<StockPriceBroadcastConsumer> logger)
    {
        _hub = hub;
        _pollingControl = pollingControl;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StockPriceUpdate> context)
    {
        var msg = context.Message;

        // Clients subscribed to this symbol, plus clients subscribed to everything
        await _hub.Clients.Groups(msg.symbol, "ALL").SendAsync("PriceUpdated", msg, context.CancellationToken);

        _logger.LogInformation("Broadcast {Symbol} @ {Price}", msg.symbol, msg.price);
    }
}
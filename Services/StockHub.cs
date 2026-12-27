// Hubs/StockHub.cs
using Microsoft.AspNetCore.SignalR;

namespace StockTrackerApp.Hubs;

public class StockHub : Hub
{
    // Optional: Allow clients to subscribe to specific tickers (e.g., "AAPL", "MSFT")
    public Task JoinSymbolGroup(string symbol)
       => Groups.AddToGroupAsync(Context.ConnectionId, symbol.Trim().ToUpperInvariant());

    public Task LeaveSymbolGroup(string symbol)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, symbol.Trim().ToUpperInvariant());
}
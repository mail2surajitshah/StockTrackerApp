// using MassTransit;
// using Microsoft.EntityFrameworkCore;
// using StockTrackerApp.Contracts;
// using StockTrackerApp.Data;
// using StockTrackerApp.Interfaces;

// namespace StockTrackerApp.Services;

// public class StockPriceConsumer : IConsumer<StockPriceUpdate>
// {
//     private readonly AppDbContext _db;
//     private readonly IPollingControl _pollingControl;
//     private readonly ILogger<StockPriceConsumer> _logger;

//     public StockPriceConsumer(
//         AppDbContext db,
//         IPollingControl pollingControl,
//         ILogger<StockPriceConsumer> logger)
//     {
//         _db = db;
//         _pollingControl = pollingControl;
//         _logger = logger;
//     }

//     public async Task Consume(ConsumeContext<StockPriceUpdate> context)
//     {
//         var msg = context.Message;
//         var ct = context.CancellationToken;

//         var exists = await _db.stock_master.AnyAsync(p => p.symbol == msg.symbol && p.price == msg.price, ct);

//         if (exists)
//         {
//             _logger.LogInformation(
//                 "Entry for {symbol} at {price} already exists. Stopping polling.",
//                 msg.symbol, msg.price);
//             _pollingControl.Stop();
//             return;
//         }

//         _db.stock_master.Add(new StockPriceEntity
//         {
//             id = 0,
//             name = msg.symbol,
//             symbol = msg.symbol,
//             price = msg.price
//         });

//         await _db.SaveChangesAsync(ct);
//     }
// }




using System.Net.Http.Json;
using MassTransit;
using StockTrackerApp.Contracts;
using StockTrackerApp.Interfaces;

namespace StockTrackerApp.Services;

public class StockPriceConsumer : IConsumer<StockPriceUpdate>
{
    // private readonly HttpClient _httpClient;
    private readonly IPollingControl _pollingControl;
    private readonly ILogger<StockPriceConsumer> _logger;

    public StockPriceConsumer(
        IPollingControl pollingControl,
        ILogger<StockPriceConsumer> logger)
    {
        _pollingControl = pollingControl;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StockPriceUpdate> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;
        // _httpClient = httpClient;
        var _httpClient = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5190")
        };

        // // 1. Check if the stock already exists at this price via GET /api/Stocks
        // var existingStocks = await _httpClient.GetFromJsonAsync<List<StockApiDto>>("/api/Stocks", ct);
        // var exists = existingStocks?.Any(s =>
        //     string.Equals(s.symbol, msg.symbol, StringComparison.OrdinalIgnoreCase) &&
        //     s.price == msg.price) ?? false;

        // if (exists)
        // {
        //     _logger.LogInformation(
        //         "Entry for {symbol} at {price} already exists. Stopping polling.",
        //         msg.symbol, msg.price);
        //     _pollingControl.Stop();
        //     return;
        // }

        // 2. Create/update via POST /api/Stocks
        var payload = new StockApiDto
        {
            id = 0,
            name = msg.symbol,
            symbol = msg.symbol,
            price = msg.price
        };
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/api/Stocks", payload, ct);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            _logger.LogInformation(ex.Message);
            _pollingControl.Stop();
        }
    }

    private sealed class StockApiDto
    {
        public int id { get; set; }
        public string name { get; set; } = string.Empty;
        public string symbol { get; set; } = string.Empty;
        public decimal price { get; set; }
    }
}
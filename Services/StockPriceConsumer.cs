// using MassTransit;
// using StockTrackerApp.Contracts;
// using StockTrackerApp.Data;
// using StockTrackerApp.Interfaces;

// namespace StockTrackerApp.Services;

// public class StockPriceConsumer : IConsumer<StockPriceUpdate>
// {
//     private readonly AppDbContext _db;

//     public StockPriceConsumer(AppDbContext db) => _db = db;

//     public async Task Consume(ConsumeContext<StockPriceUpdate> context)
//     {
//         var msg = context.Message;
//         _db.stock_master.Add(new StockPriceEntity
//         {
//             id = 0,
//             name = msg.symbol,
//             symbol = msg.symbol,
//             price = msg.price
//         });
//         await _db.SaveChangesAsync();
//     }
// }

using MassTransit;
using Microsoft.EntityFrameworkCore;
using StockTrackerApp.Contracts;
using StockTrackerApp.Data;
using StockTrackerApp.Interfaces;

namespace StockTrackerApp.Services;

public class StockPriceConsumer : IConsumer<StockPriceUpdate>
{
    private readonly AppDbContext _db;
    private readonly IPollingControl _pollingControl;
    private readonly ILogger<StockPriceConsumer> _logger;

    public StockPriceConsumer(
        AppDbContext db,
        IPollingControl pollingControl,
        ILogger<StockPriceConsumer> logger)
    {
        _db = db;
        _pollingControl = pollingControl;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StockPriceUpdate> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        var exists = await _db.stock_master.AnyAsync(p => p.symbol == msg.symbol && p.price == msg.price, ct);

        if (exists)
        {
            _logger.LogInformation(
                "Entry for {symbol} at {price} already exists. Stopping polling.",
                msg.symbol, msg.price);
            _pollingControl.Stop();
            return; // don't insert a duplicate
        }

        _db.stock_master.Add(new StockPriceEntity
        {
            id = 0,
            name = msg.symbol,
            symbol = msg.symbol,
            price = msg.price
            // symbol = msg.symbol,
            // Price = msg.Price,
            // ChangePercent = msg.ChangePercent,
            // Created_at = msg.Created_at
        });

        await _db.SaveChangesAsync(ct);
    }
}
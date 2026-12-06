namespace StockTrackerApp.Contracts;
public record StockPriceUpdate(
    string symbol,
    decimal price,
    DateTime created_at
);
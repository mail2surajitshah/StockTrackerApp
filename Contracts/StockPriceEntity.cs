
namespace StockTrackerApp.Contracts;
public class StockPriceEntity
{
    public int id { get; set; }
    public string symbol { get; set; } = string.Empty;
    public string name { get; set; } = string.Empty;
    public decimal price { get; set; }
    public DateTime created_at { get; set; }
}
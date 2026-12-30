using MassTransit;
using StockTrackerApp.Contracts;
using System.Text.Json;

namespace StockTrackerApp.Services;

public class StockPollingService : BackgroundService
{
    private static readonly HttpClient _client = new()
    {
        BaseAddress = new Uri("https://downstox.com/"),
        Timeout = TimeSpan.FromSeconds(20)
    };
    // _client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0 Safari/537.36");
    // _client.DefaultRequestHeaders.Accept.ParseAdd("application/json");

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<StockPollingService> _logger;
    private readonly string _symbolsFilePath;
    private readonly TimeSpan _interval;

    public StockPollingService(
        IServiceScopeFactory scopeFactory,
        ILogger<StockPollingService> logger,
        IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        var fileName = configuration["Polling:SymbolsFile"] ?? "stocks.txt";
        var folderPath = configuration["Polling:SymbolsFilePath"];
        _symbolsFilePath = string.IsNullOrEmpty(folderPath) ? Path.Combine(AppContext.BaseDirectory, fileName) : Path.Combine(folderPath, fileName);
        var seconds = configuration.GetValue("Polling:IntervalSeconds", 10);
        _interval = TimeSpan.FromSeconds(seconds);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {

                var symbols = await LoadSymbolsAsync(stoppingToken);

                if (symbols.Count == 0)
                {
                    _logger.LogWarning("No symbols found in {Path}", _symbolsFilePath);
                }
                else
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

                    foreach (var symbol in symbols)
                    {
                        stoppingToken.ThrowIfCancellationRequested();
                        try
                        {
                            var (price, changePercent) = await FetchPriceAsync(symbol, stoppingToken);

                            await publishEndpoint.Publish(new StockPriceUpdate(symbol, price, DateTime.UtcNow), stoppingToken);

                            _logger.LogInformation("Published update for {Symbol}", symbol);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            // One bad symbol must not stop the others
                            _logger.LogError(ex, "Failed to process {Symbol}", symbol);
                        }
                    }
                }

                await Task.Delay(_interval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break; // normal shutdown
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Polling cycle failed");
                try { await Task.Delay(_interval, stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }

        _logger.LogInformation("Polling stopped.");
    }

    private async Task<List<string>> LoadSymbolsAsync(CancellationToken ct)
    {
        if (!File.Exists(_symbolsFilePath))
        {
            _logger.LogError("Symbols file not found: {Path}", _symbolsFilePath);
            return new List<string>();
        }

        var lines = await File.ReadAllLinesAsync(_symbolsFilePath, ct);

        return lines
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('#'))
            .Select(l => l.Split('|')[0].Trim())
            .Where(symbol => symbol.Length > 0)
            .Select(symbol => symbol.ToUpperInvariant())
            .Distinct()
            .ToList();
    }

    private async Task<(decimal Price, decimal ChangePercent)> FetchPriceAsync(string symbol, CancellationToken stoppingToken)
    {
        _logger.LogInformation("Fetching {symbol}...", symbol);
        using var response = await _client.GetAsync($"api/stocks/{Uri.EscapeDataString(symbol)}", stoppingToken);

        var json = await response.Content.ReadAsStringAsync(stoppingToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Stock API returned {(int)response.StatusCode}: {json}");
        }

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        decimal price;
        decimal changePercent;

        // 1. Prefer live market data when available and not null
        if (root.TryGetProperty("live", out var live) &&
            live.ValueKind == JsonValueKind.Object &&
            live.TryGetProperty("ltp", out var ltp) &&
            ltp.TryGetDecimal(out price))
        {
            changePercent = live.TryGetProperty("changePct", out var changePct) && changePct.TryGetDecimal(out var pct)
                ? pct
                : 0m;
        }
        // 2. Fallback to fundamentals.cmp when "live" is null (e.g., market closed)
        else if (root.TryGetProperty("fundamentals", out var fundamentals) &&
                 fundamentals.ValueKind == JsonValueKind.Object &&
                 fundamentals.TryGetProperty("cmp", out var cmp) &&
                 cmp.TryGetDecimal(out price))
        {
            changePercent = 0m;
            _logger.LogWarning("Live data is null for {symbol}; falling back to fundamentals.cmp", symbol);
        }
        else
        {
            throw new InvalidOperationException($"Response for '{symbol}' is missing both live and fallback price data: {json}");
        }

        _logger.LogInformation("Fetched {symbol}: Price={price}, ChangePercent={changePercent}", symbol, price, changePercent);

        return (price, changePercent);
    }

}
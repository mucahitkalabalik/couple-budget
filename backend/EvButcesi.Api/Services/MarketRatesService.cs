using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace EvButcesi.Api.Services;

public record MarketRateItem(string Code, string Name, decimal Buy, decimal Sell, string Change);

public record MarketRatesResponse(
    string Source,
    DateTime FetchedAtUtc,
    string? ApiUpdatedAt,
    List<MarketRateItem> Rates
);

public class MarketRatesService
{
    private const string CacheKey = "MarketRates_Truncgil";
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<MarketRatesService> _logger;

    private static readonly (string ApiKey, string Code, string Name)[] TrackedKeys =
    [
        ("USD", "USD", "Amerikan Doları"),
        ("EUR", "EUR", "Euro"),
        ("gram-altin", "GRAM", "Gram Altın"),
        ("ceyrek-altin", "CEYREK", "Çeyrek Altın"),
        ("yarim-altin", "YARIM", "Yarım Altın")
    ];

    public MarketRatesService(HttpClient http, IMemoryCache cache, ILogger<MarketRatesService> logger)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
    }

    public async Task<MarketRatesResponse> GetRatesAsync(bool forceRefresh = false, CancellationToken ct = default)
    {
        if (!forceRefresh && _cache.TryGetValue(CacheKey, out MarketRatesResponse? cached) && cached is not null)
            return cached;

        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "https://finans.truncgil.com/today.json");
            req.Headers.UserAgent.ParseAdd("EvButcesi/1.0");
            using var res = await _http.SendAsync(req, ct);
            res.EnsureSuccessStatusCode();

            await using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            string? apiUpdatedAt = root.TryGetProperty("Update_Date", out var upd) ? upd.GetString() : null;
            var tr = new CultureInfo("tr-TR");
            var items = new List<MarketRateItem>();

            foreach (var (apiKey, code, name) in TrackedKeys)
            {
                if (!root.TryGetProperty(apiKey, out var node)) continue;

                decimal buy = ParseTrDecimal(node, "Alış", tr);
                decimal sell = ParseTrDecimal(node, "Satış", tr);
                string change = node.TryGetProperty("Değişim", out var chg) ? (chg.GetString() ?? "0%") : "0%";

                if (sell > 0)
                    items.Add(new MarketRateItem(code, name, buy, sell, change));
            }

            if (items.Count > 0)
            {
                var result = new MarketRatesResponse("finans.truncgil.com", DateTime.UtcNow, apiUpdatedAt, items);
                _cache.Set(CacheKey, result, TimeSpan.FromMinutes(5));
                return result;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Canlı kur alınamadı (finans.truncgil.com).");
        }

        if (_cache.TryGetValue(CacheKey, out MarketRatesResponse? stale) && stale is not null)
            return stale;

        // Çevrimdışı / hata durumunda son bilinen güvenli varsayılan
        return new MarketRatesResponse(
            "fallback",
            DateTime.UtcNow,
            null,
            [
                new("USD", "Amerikan Doları", 51.61m, 51.62m, "%0,00"),
                new("EUR", "Euro", 55.29m, 55.36m, "%0,00"),
                new("GRAM", "Gram Altın", 6037.72m, 6038.65m, "%0,00"),
                new("CEYREK", "Çeyrek Altın", 9877.00m, 9997.00m, "%0,00"),
                new("YARIM", "Yarım Altın", 19591.00m, 19982.00m, "%0,00")
            ]
        );
    }

    private static decimal ParseTrDecimal(JsonElement node, string propName, CultureInfo tr)
    {
        if (!node.TryGetProperty(propName, out var prop)) return 0m;
        var raw = prop.GetString()?.Replace("$", "").Trim();
        return decimal.TryParse(raw, NumberStyles.Any, tr, out var val) ? val : 0m;
    }
}

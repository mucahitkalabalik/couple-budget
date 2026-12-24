using EvButcesi.Api.Data;
using EvButcesi.Api.Models;
using EvButcesi.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Xml.Linq;

namespace EvButcesi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InsightsController : ControllerBase
{
    private const string NewsCacheKey = "TrEconomyNews_RSS";
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly MarketRatesService _ratesService;
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;

    public InsightsController(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        MarketRatesService ratesService,
        IHttpClientFactory httpFactory,
        IMemoryCache cache)
    {
        _db = db;
        _userManager = userManager;
        _ratesService = ratesService;
        _http = httpFactory.CreateClient();
        _cache = cache;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct = default)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var ratesTask = _ratesService.GetRatesAsync(false, ct);
        var newsTask = GetLiveNewsAsync(ct);

        var savingsTx = await _db.Transactions
            .Where(t => t.HouseholdId == user.HouseholdId && t.Type == TransactionType.Savings)
            .ToListAsync(ct);

        decimal goldTotal = savingsTx
            .Where(t => t.AssetType is "Gram Altın" or "Çeyrek Altın" or "Yarım Altın" or "Altın")
            .Sum(t => t.Amount);
        decimal fxTotal = savingsTx
            .Where(t => t.AssetType is "USD" or "EUR")
            .Sum(t => t.Amount);
        decimal tlTotal = savingsTx
            .Where(t => t.AssetType is null or "TL" or "Fon")
            .Sum(t => t.Amount);

        decimal total = goldTotal + fxTotal + tlTotal;
        double goldPct = total > 0 ? Math.Round((double)(goldTotal / total * 100), 1) : 0;
        double fxPct = total > 0 ? Math.Round((double)(fxTotal / total * 100), 1) : 0;
        double tlPct = total > 0 ? Math.Round((double)(tlTotal / total * 100), 1) : 0;

        await Task.WhenAll(ratesTask, newsTask);
        var rates = await ratesTask;
        var news = await newsTask;

        var usdRate = rates.Rates.FirstOrDefault(r => r.Code == "USD")?.Sell ?? 51.62m;
        var eurRate = rates.Rates.FirstOrDefault(r => r.Code == "EUR")?.Sell ?? 55.36m;
        var gramRate = rates.Rates.FirstOrDefault(r => r.Code == "GRAM")?.Sell ?? 6038.65m;

        var recommendations = new List<object>
        {
            new
            {
                asset = "Altın (Gram / Çeyrek)",
                suggestedShare = 40,
                priority = "Güçlü Öneri",
                badgeColor = "amber",
                reason = "Türkiye'de hanehalkı enflasyon beklentisi (%43,4) ve küresel belirsizlikler nedeniyle altın enflasyona karşı en güçlü uzun vadeli koruma aracı olmayı sürdürüyor. Küçük birikimlerde işçilik maliyeti düşük olduğu için Gram Altın, fiziki birikimde Çeyrek Altın öne çıkıyor.",
                currentShare = goldPct
            },
            new
            {
                asset = "TL (Para Piyasası Fonu / Vadeli)",
                suggestedShare = 35,
                priority = "Kısa Vade Avantajlı",
                badgeColor = "emerald",
                reason = $"TCMB politika faizinin %36 seviyesinde sıkı tutulması ve 12 aylık USD/TL beklentisinin (~61,9 ₺, yaklaşık %{Math.Round((61.9m - usdRate) / usdRate * 100, 0)} artış) faizin altında kalması, kısa-orta vadede TL Para Piyasası Fonu ve vadeli mevduatta reel getiri fırsatı sunuyor.",
                currentShare = tlPct
            },
            new
            {
                asset = "Döviz (USD / EUR)",
                suggestedShare = 25,
                priority = "Sepet Çeşitlendirme",
                badgeColor = "sky",
                reason = $"Güncel USD ({usdRate:N2} ₺) ve EUR ({eurRate:N2} ₺) kurları sıkı para politikası nedeniyle yatay-ılımlı seyretse de olası kur şoklarına karşı sigorta amacıyla sepetin %20-25'inin USD ve EUR arasında bölünmesi riski azaltır.",
                currentShare = fxPct
            }
        };

        var personalTips = new List<string>();
        if (total == 0)
        {
            personalTips.Add("Henüz kayıtlı birikiminiz görünmüyor. İlk adım olarak acil durum fonu için TL Para Piyasası Fonu + Gram/Çeyrek Altın ile dengeli başlangıç yapabilirsiniz.");
        }
        else
        {
            if (goldPct < 25)
                personalTips.Add($"Mevcut birikimlerinizde Altın oranı %{goldPct}. Enflasyon koruması için yeni eklemelerde Gram veya Çeyrek Altın ağırlığını artırmanız faydalı olabilir.");
            if (tlPct < 20)
                personalTips.Add($"TL / Fon oranınız %{tlPct}. %36 politika faizi ortamında kısa vadeli nakit ihtiyaçlarınız için TL Para Piyasası Fonu yüksek günlük getiri sağlar.");
            if (fxPct < 15)
                personalTips.Add($"Döviz (USD/EUR) oranınız %{fxPct}. Kur riskine karşı portföyünüzü çeşitlendirmek için kademeli USD veya EUR ekleyebilirsiniz.");
            if (personalTips.Count == 0)
                personalTips.Add("Mevcut birikim dağılımınız Altın, TL ve Döviz arasında oldukça dengeli görünüyor.");
        }

        var xTopics = new[]
        {
            new { tag = "#GramAltın", desc = "X'te güncel gram & çeyrek altın yorumları", url = "https://x.com/search?q=%23GramAlt%C4%B1n%20OR%20%22gram%20alt%C4%B1n%22&src=typed_query&f=live" },
            new { tag = "#DolarTL", desc = "X'te güncel Dolar/TL ve kur beklentileri", url = "https://x.com/search?q=%23DolarTL%20OR%20%22dolar%20tl%22&src=typed_query&f=live" },
            new { tag = "#TCMB & Faiz", desc = "Merkez Bankası kararları ve ekonomist yorumları", url = "https://x.com/search?q=TCMB%20faiz%20ekonomi&src=typed_query&f=live" },
            new { tag = "#Enflasyon & Fon", desc = "Mevduat, para piyasası fonları ve enflasyon", url = "https://x.com/search?q=enflasyon%20%22para%20piyasas%C4%B1%22&src=typed_query&f=live" }
        };

        return Ok(new
        {
            macro = new
            {
                policyRate = "%36,0",
                inflationExpectation = "%29,93",
                householdInflation = "%43,37",
                usd12MonthExpectation = "61,89 ₺",
                currentUsd = usdRate,
                currentEur = eurRate,
                currentGram = gramRate
            },
            portfolio = new
            {
                total,
                goldTotal,
                fxTotal,
                tlTotal,
                goldPct,
                fxPct,
                tlPct
            },
            recommendations,
            personalTips,
            news,
            xTopics,
            disclaimer = "Bu ekran güncel TCMB verileri, canlı piyasa kurları ve ekonomi haberlerine dayalı bilgilendirme sunar; lisanslı yatırım danışmanlığı veya kesin yatırım tavsiyesi değildir."
        });
    }

    private async Task<List<object>> GetLiveNewsAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(NewsCacheKey, out List<object>? cached) && cached is not null)
            return cached;

        var items = new List<object>();
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get,
                "https://news.google.com/rss/search?q=T%C3%BCrkiye+ekonomi+dolar+alt%C4%B1n+TCMB&hl=tr&gl=TR&ceid=TR:tr");
            req.Headers.UserAgent.ParseAdd("EvButcesi/1.0");
            using var res = await _http.SendAsync(req, ct);
            res.EnsureSuccessStatusCode();

            var xml = await res.Content.ReadAsStringAsync(ct);
            var doc = XDocument.Parse(xml);
            items = doc.Descendants("item")
                .Take(6)
                .Select(x => (object)new
                {
                    title = x.Element("title")?.Value ?? "",
                    link = x.Element("link")?.Value ?? "",
                    pubDate = x.Element("pubDate")?.Value ?? "",
                    source = x.Element("source")?.Value ?? "Ekonomi Haberi"
                })
                .ToList();

            if (items.Count > 0)
                _cache.Set(NewsCacheKey, items, TimeSpan.FromMinutes(15));
        }
        catch
        {
            // Sessizce boş liste dön, uygulama çalışmaya devam etsin
        }

        return items;
    }
}

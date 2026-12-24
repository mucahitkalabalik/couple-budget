using EvButcesi.Api.Data;
using EvButcesi.Api.Models;
using EvButcesi.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace EvButcesi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AssistantController : ControllerBase
{
    private readonly GeminiService _gemini;
    private readonly FinanceContextBuilder _contextBuilder;
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AssistantController(
        GeminiService gemini,
        FinanceContextBuilder contextBuilder,
        AppDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        _gemini = gemini;
        _contextBuilder = contextBuilder;
        _db = db;
        _userManager = userManager;
    }

    [HttpGet("status")]
    public IActionResult Status() => Ok(new { configured = _gemini.IsConfigured });

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] AssistantChatRequest request, CancellationToken ct)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (!_gemini.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Gemini API anahtarı sunucuda tanımlı değil." });

        var year = request.Year ?? DateTime.Today.Year;
        var month = request.Month ?? DateTime.Today.Month;
        var financeContext = await _contextBuilder.BuildAsync(user.HouseholdId, year, month, ct);

        var systemPrompt = $"""
            Sen EvBütçesi uygulamasının samimi, net ve pratik Türkçe finans asistanısın.
            Aşağıdaki gerçek hane finans verilerine bakarak kullanıcının sorularını yanıtla.
            Kurallar:
            - Sadece verilen verideki sayıları kullan, asla uydurma.
            - Cevapları kısa, anlaşılır ve maddeli ver.
            - Para birimlerini TL (₺) olarak yaz.
            - Şu an konuşan kişi: {user.DisplayName}.

            HANE FİNANS VERİSİ:
            {financeContext}
            """;

        var turns = new List<GeminiTurn>();
        if (request.History is not null)
        {
            foreach (var h in request.History.TakeLast(8))
                turns.Add(new GeminiTurn(h.Role, h.Text));
        }
        turns.Add(new GeminiTurn("user", request.Message.Trim()));

        try
        {
            var reply = await _gemini.GenerateAsync(systemPrompt, turns, ct: ct);
            return Ok(new { reply });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("monthly-review")]
    public async Task<IActionResult> MonthlyReview([FromQuery] int? year, [FromQuery] int? month, CancellationToken ct)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (!_gemini.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Gemini API anahtarı sunucuda tanımlı değil." });

        var targetYear = year ?? DateTime.Today.Year;
        var targetMonth = month ?? DateTime.Today.Month;
        var financeContext = await _contextBuilder.BuildAsync(user.HouseholdId, targetYear, targetMonth, ct);

        var systemPrompt = $"""
            Sen EvBütçesi uygulamasının finans danışmanı asistanısın.
            Verilen hane verilerine göre seçili ayın kısa bir ay sonu özetini ve 2-3 tane somut, uygulanabilir tasarruf önerisi yaz.
            Kurallar:
            - Sadece verilen verideki sayıları kullan.
            - Önce 2-3 cümlelik net bir ay özeti yaz (gelir, gider, birikim, önceki aya göre fark).
            - Ardından "Tasarruf Önerileri" başlığıyla 2-3 somut madde yaz.
            - Düz metin, samimi ve sade Türkçe kullan.

            HANE FİNANS VERİSİ:
            {financeContext}
            """;

        try
        {
            var summary = await _gemini.GenerateAsync(
                systemPrompt,
                [new GeminiTurn("user", $"{targetYear}-{targetMonth:D2} dönemi için ay sonu özetini ve tasarruf önerilerini oluştur.")],
                ct: ct);

            return Ok(new { summary, year = targetYear, month = targetMonth });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("parse-receipt")]
    public async Task<IActionResult> ParseReceipt([FromForm] IFormFile file, CancellationToken ct)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (!_gemini.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "Gemini API anahtarı tanımlı değil." });

        if (file is null || file.Length == 0 || file.Length > 8 * 1024 * 1024)
            return BadRequest(new { message = "Geçerli bir fiş fotoğrafı seçin (en fazla 8 MB)." });

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        var categories = await _db.Categories
            .Where(c => c.HouseholdId == user.HouseholdId && (c.Type == TransactionType.Expense || c.Type == TransactionType.FixedCost))
            .Select(c => new { c.Id, c.Name, type = c.Type.ToString() })
            .ToListAsync(ct);

        var catListText = string.Join(", ", categories.Select(c => $"{c.Id}:{c.Name}"));
        var systemPrompt = $$"""
            Bu fiş veya fatura fotoğrafını oku ve sadece geçerli JSON döndür.
            Kullanılabilir kategoriler (Id:Ad): {{catListText}}
            JSON formatı:
            {
              "title": "Mağaza veya kısa açıklama (string)",
              "amount": 0.00,
              "categoryId": 0,
              "transactionDate": "YYYY-MM-DD veya boş string"
            }
            Kurallar:
            - amount genel toplam (ödenecek tutar) olmalı, sayısal değer ver.
            - categoryId listeden en uygun kategorinin Id'si olmalı.
            - Tarih okunamıyorsa "" döndür.
            """;

        try
        {
            var jsonText = await _gemini.GenerateAsync(
                systemPrompt,
                [new GeminiTurn("user", "Bu fişin bilgilerini JSON olarak çıkar.")],
                imageBytes: bytes,
                imageMimeType: file.ContentType,
                jsonOutput: true,
                ct: ct);

            using var doc = JsonDocument.Parse(jsonText);
            var root = doc.RootElement;
            var title = root.TryGetProperty("title", out var tEl) ? tEl.GetString() : "Fiş Harcaması";
            decimal amount = root.TryGetProperty("amount", out var aEl) && aEl.TryGetDecimal(out var d) ? d : 0m;
            int? categoryId = root.TryGetProperty("categoryId", out var cEl) && cEl.TryGetInt32(out var cid) ? cid : null;
            var dateStr = root.TryGetProperty("transactionDate", out var dtEl) ? dtEl.GetString() : "";

            return Ok(new { title, amount, categoryId, transactionDate = dateStr, engine = "gemini" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace EvButcesi.Api.Services;

public class GeminiNotConfiguredException : Exception
{
    public GeminiNotConfiguredException()
        : base("Gemini API anahtarı sunucuda tanımlı değil (Gemini:ApiKey).") { }
}

public record GeminiTurn(string Role, string Text);

public class GeminiService
{
    private readonly HttpClient _http;
    private readonly ILogger<GeminiService> _logger;
    private readonly string? _apiKey;
    private readonly string _model;

    public GeminiService(HttpClient http, IConfiguration config, ILogger<GeminiService> logger)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(60);
        _logger = logger;
        _apiKey = config["Gemini:ApiKey"];
        _model = string.IsNullOrWhiteSpace(config["Gemini:Model"]) ? "gemini-flash-latest" : config["Gemini:Model"]!;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    /// <summary>
    /// Gemini generateContent çağrısı yapar ve modelin metin cevabını döner.
    /// </summary>
    public async Task<string> GenerateAsync(
        string systemInstruction,
        IReadOnlyList<GeminiTurn> turns,
        byte[]? imageBytes = null,
        string? imageMimeType = null,
        bool jsonOutput = false,
        CancellationToken ct = default)
    {
        if (!IsConfigured) throw new GeminiNotConfiguredException();

        var contents = new List<object>();
        for (int i = 0; i < turns.Count; i++)
        {
            var turn = turns[i];
            var parts = new List<object> { new { text = turn.Text } };

            // Görseli son kullanıcı mesajına ekle
            if (imageBytes is not null && i == turns.Count - 1)
            {
                parts.Insert(0, new
                {
                    inlineData = new
                    {
                        mimeType = imageMimeType ?? "image/jpeg",
                        data = Convert.ToBase64String(imageBytes)
                    }
                });
            }

            contents.Add(new { role = turn.Role == "model" ? "model" : "user", parts });
        }

        var body = new Dictionary<string, object>
        {
            ["systemInstruction"] = new { parts = new[] { new { text = systemInstruction } } },
            ["contents"] = contents,
            ["generationConfig"] = jsonOutput
                ? new { temperature = 0.2, responseMimeType = "application/json" }
                : new { temperature = 0.4, responseMimeType = "text/plain" }
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent";
        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("x-goog-api-key", _apiKey);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var res = await _http.SendAsync(req, ct);
        var raw = await res.Content.ReadAsStringAsync(ct);

        if (!res.IsSuccessStatusCode)
        {
            _logger.LogWarning("Gemini hatası {Status}: {Body}", (int)res.StatusCode, raw.Length > 500 ? raw[..500] : raw);
            throw new InvalidOperationException(res.StatusCode == System.Net.HttpStatusCode.TooManyRequests
                ? "Gemini kullanım limiti doldu, biraz sonra tekrar deneyin."
                : "Gemini şu an cevap veremedi, lütfen tekrar deneyin.");
        }

        using var doc = JsonDocument.Parse(raw);
        if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
            throw new InvalidOperationException("Gemini boş cevap döndü.");

        var sb = new StringBuilder();
        var first = candidates[0];
        if (first.TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var partsEl))
        {
            foreach (var p in partsEl.EnumerateArray())
            {
                if (p.TryGetProperty("text", out var t)) sb.Append(t.GetString());
            }
        }

        var text = sb.ToString().Trim();
        if (string.IsNullOrEmpty(text))
            throw new InvalidOperationException("Gemini boş cevap döndü.");

        return text;
    }
}

using EvButcesi.Api.Data;
using EvButcesi.Api.Models;
using EvButcesi.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EvButcesi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class RatesController : ControllerBase
{
    private readonly MarketRatesService _ratesService;
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public RatesController(MarketRatesService ratesService, AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _ratesService = ratesService;
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] bool refresh = false, CancellationToken ct = default)
    {
        var result = await _ratesService.GetRatesAsync(refresh, ct);
        return Ok(result);
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> GetAlerts(CancellationToken ct = default)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var rates = await _ratesService.GetRatesAsync(false, ct);
        var rateMap = rates.Rates.ToDictionary(r => r.Code, r => r);

        var alerts = await _db.RateAlerts
            .Where(a => a.HouseholdId == user.HouseholdId && a.IsActive)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(ct);

        var result = alerts.Select(a =>
        {
            rateMap.TryGetValue(a.AssetCode, out var rate);
            var currentPrice = rate?.Sell ?? 0m;
            bool triggered = currentPrice > 0 && (
                (a.Condition == "below" && currentPrice <= a.TargetPrice) ||
                (a.Condition == "above" && currentPrice >= a.TargetPrice)
            );

            return new
            {
                a.Id,
                a.AssetCode,
                assetName = rate?.Name ?? a.AssetCode,
                a.Condition,
                a.TargetPrice,
                currentPrice,
                triggered
            };
        });

        return Ok(result);
    }

    [HttpPost("alerts")]
    public async Task<IActionResult> CreateAlert([FromBody] CreateRateAlertRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var alert = new RateAlert
        {
            HouseholdId = user.HouseholdId,
            AssetCode = request.AssetCode.Trim().ToUpperInvariant(),
            Condition = request.Condition == "above" ? "above" : "below",
            TargetPrice = request.TargetPrice
        };

        _db.RateAlerts.Add(alert);
        await _db.SaveChangesAsync();

        return Ok(new { alert.Id, message = "Kur alarmı oluşturuldu." });
    }

    [HttpDelete("alerts/{id:int}")]
    public async Task<IActionResult> DeleteAlert(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var alert = await _db.RateAlerts.FirstOrDefaultAsync(a => a.Id == id && a.HouseholdId == user.HouseholdId);
        if (alert is null) return NotFound();

        _db.RateAlerts.Remove(alert);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Alarm silindi." });
    }
}

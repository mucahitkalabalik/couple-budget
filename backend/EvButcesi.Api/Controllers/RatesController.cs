using EvButcesi.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EvButcesi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class RatesController : ControllerBase
{
    private readonly MarketRatesService _ratesService;

    public RatesController(MarketRatesService ratesService)
    {
        _ratesService = ratesService;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] bool refresh = false, CancellationToken ct = default)
    {
        var result = await _ratesService.GetRatesAsync(refresh, ct);
        return Ok(result);
    }
}

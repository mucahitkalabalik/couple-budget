using EvButcesi.Api.Data;
using EvButcesi.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EvButcesi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class QuickTemplatesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public QuickTemplatesController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var items = await _db.QuickTemplates
            .Include(q => q.Category)
            .Where(q => q.HouseholdId == user.HouseholdId)
            .OrderBy(q => q.Title)
            .Select(q => new
            {
                q.Id,
                q.Title,
                q.Amount,
                type = q.Type.ToString(),
                scope = q.Scope.ToString(),
                q.PaymentMethod,
                q.CategoryId,
                categoryName = q.Category != null ? q.Category.Name : "",
                categoryColor = q.Category != null ? q.Category.Color : "#f97316"
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateQuickTemplateRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var cat = await _db.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.HouseholdId == user.HouseholdId);
        if (cat is null) return BadRequest(new { message = "Geçersiz kategori." });

        var tpl = new QuickTemplate
        {
            HouseholdId = user.HouseholdId,
            CategoryId = request.CategoryId,
            Title = request.Title.Trim(),
            Amount = request.Amount,
            Type = request.Type,
            Scope = request.Scope,
            PaymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Kart" : request.PaymentMethod.Trim()
        };

        _db.QuickTemplates.Add(tpl);
        await _db.SaveChangesAsync();

        return Ok(new { tpl.Id, message = "Hızlı şablon eklendi." });
    }

    [HttpPost("{id:int}/use")]
    public async Task<IActionResult> Use(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var tpl = await _db.QuickTemplates.FirstOrDefaultAsync(q => q.Id == id && q.HouseholdId == user.HouseholdId);
        if (tpl is null) return NotFound(new { message = "Şablon bulunamadı." });

        var tx = new FinancialTransaction
        {
            HouseholdId = user.HouseholdId,
            UserId = user.Id,
            CategoryId = tpl.CategoryId,
            Type = tpl.Type,
            Scope = tpl.Scope,
            Title = tpl.Title,
            Amount = tpl.Amount,
            TransactionDate = DateTime.Today,
            PaymentMethod = tpl.PaymentMethod,
            Notes = "Hızlı şablondan eklendi"
        };

        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();

        return Ok(new { message = $"{tpl.Title} ({tpl.Amount:N0} ₺) eklendi." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var tpl = await _db.QuickTemplates.FirstOrDefaultAsync(q => q.Id == id && q.HouseholdId == user.HouseholdId);
        if (tpl is null) return NotFound();

        _db.QuickTemplates.Remove(tpl);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Şablon silindi." });
    }
}

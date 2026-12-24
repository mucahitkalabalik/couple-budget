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
public class ShoppingController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ShoppingController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var items = await _db.ShoppingItems
            .Include(s => s.Category)
            .Include(s => s.CreatedByUser)
            .Where(s => s.HouseholdId == user.HouseholdId)
            .OrderBy(s => s.IsPurchased)
            .ThenByDescending(s => s.CreatedAtUtc)
            .Select(s => new
            {
                s.Id,
                s.Title,
                s.EstimatedAmount,
                s.ActualAmount,
                s.Priority,
                s.Notes,
                s.IsPurchased,
                s.PurchasedAtUtc,
                s.CreatedAtUtc,
                s.CategoryId,
                categoryName = s.Category != null ? s.Category.Name : "",
                categoryColor = s.Category != null ? s.Category.Color : "#6366f1",
                createdByName = s.CreatedByUser != null ? s.CreatedByUser.DisplayName : "",
                createdByColor = s.CreatedByUser != null ? s.CreatedByUser.AvatarColor : "#0ea5e9"
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateShoppingItemRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var cat = await _db.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.HouseholdId == user.HouseholdId);
        if (cat is null) return BadRequest(new { message = "Geçersiz kategori." });

        var item = new ShoppingItem
        {
            HouseholdId = user.HouseholdId,
            CreatedByUserId = user.Id,
            CategoryId = request.CategoryId,
            Title = request.Title.Trim(),
            EstimatedAmount = request.EstimatedAmount,
            Priority = string.IsNullOrWhiteSpace(request.Priority) ? "Orta" : request.Priority.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
        };

        _db.ShoppingItems.Add(item);
        await _db.SaveChangesAsync();

        return Ok(new { item.Id, message = "Alınacaklar listesine eklendi." });
    }

    [HttpPost("{id:int}/purchase")]
    public async Task<IActionResult> Purchase(int id, [FromBody] PurchaseShoppingItemRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var item = await _db.ShoppingItems.FirstOrDefaultAsync(s => s.Id == id && s.HouseholdId == user.HouseholdId);
        if (item is null) return NotFound(new { message = "Kayıt bulunamadı." });
        if (item.IsPurchased) return BadRequest(new { message = "Bu ürün zaten alınmış görünüyor." });

        var finalAmount = request.ActualAmount is > 0 ? request.ActualAmount.Value : item.EstimatedAmount;

        item.IsPurchased = true;
        item.ActualAmount = finalAmount;
        item.PurchasedAtUtc = DateTime.UtcNow;

        var tx = new FinancialTransaction
        {
            HouseholdId = user.HouseholdId,
            UserId = user.Id,
            CategoryId = item.CategoryId,
            Type = TransactionType.Expense,
            Scope = TransactionScope.Shared,
            Title = item.Title,
            Notes = string.IsNullOrWhiteSpace(item.Notes) ? "Alınacaklar listesinden eklendi" : item.Notes,
            Amount = finalAmount,
            TransactionDate = DateTime.Today,
            PaymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Kart" : request.PaymentMethod.Trim()
        };

        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();

        return Ok(new { message = $"{item.Title} alındı olarak işaretlendi ve harcamalara eklendi." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var item = await _db.ShoppingItems.FirstOrDefaultAsync(s => s.Id == id && s.HouseholdId == user.HouseholdId);
        if (item is null) return NotFound();

        _db.ShoppingItems.Remove(item);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Kayıt silindi." });
    }
}

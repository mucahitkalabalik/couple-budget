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
public class SavingsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public SavingsController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var goals = await _db.SavingsGoals
            .Where(g => g.HouseholdId == user.HouseholdId)
            .OrderByDescending(g => g.CreatedAtUtc)
            .ToListAsync();

        var goalIds = goals.Select(g => g.Id).ToList();
        var savingsTx = await _db.Transactions
            .Include(t => t.User)
            .Where(t => t.HouseholdId == user.HouseholdId &&
                        t.Type == TransactionType.Savings &&
                        t.SavingsGoalId != null &&
                        goalIds.Contains(t.SavingsGoalId.Value))
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.Id)
            .ToListAsync();

        var result = goals.Select(g => new
        {
            g.Id,
            g.Title,
            g.TargetAmount,
            g.CurrentAmount,
            g.AssetType,
            g.Color,
            g.TargetDate,
            percentage = g.TargetAmount > 0 ? Math.Round((double)(g.CurrentAmount / g.TargetAmount * 100), 1) : 0,
            holdings = savingsTx
                .Where(t => t.SavingsGoalId == g.Id && t.AssetType != null && t.AssetQuantity != null && t.AssetQuantity > 0)
                .GroupBy(t => t.AssetType!)
                .Select(grp => new
                {
                    assetType = grp.Key,
                    quantity = grp.Sum(x => x.AssetQuantity ?? 0m)
                })
                .ToList(),
            contributions = savingsTx
                .Where(t => t.SavingsGoalId == g.Id)
                .Select(t => new
                {
                    t.Id,
                    t.Title,
                    t.Amount,
                    assetType = t.AssetType ?? "TL",
                    assetQuantity = t.AssetQuantity ?? t.Amount,
                    t.TransactionDate,
                    ownerName = t.User != null ? t.User.DisplayName : ""
                })
                .ToList()
        });

        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSavingsGoalRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var goal = new SavingsGoal
        {
            HouseholdId = user.HouseholdId,
            Title = request.Title.Trim(),
            TargetAmount = request.TargetAmount,
            CurrentAmount = request.CurrentAmount,
            Quantity = request.Quantity,
            AssetType = request.AssetType,
            Color = request.Color,
            TargetDate = request.TargetDate
        };

        _db.SavingsGoals.Add(goal);
        await _db.SaveChangesAsync();

        return Ok(goal);
    }

    [HttpPost("{id:int}/contribute")]
    public async Task<IActionResult> Contribute(int id, [FromBody] AddSavingsContributionRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var goal = await _db.SavingsGoals.FirstOrDefaultAsync(g => g.Id == id && g.HouseholdId == user.HouseholdId);
        if (goal is null) return NotFound(new { message = "Birikim hedefi bulunamadı." });

        var savingsCategory = await _db.Categories
            .FirstOrDefaultAsync(c => c.HouseholdId == user.HouseholdId && c.Type == TransactionType.Savings);

        if (savingsCategory is null)
            return BadRequest(new { message = "Birikim kategorisi bulunamadı." });

        var assetType = string.IsNullOrWhiteSpace(request.AssetType) ? "TL" : request.AssetType.Trim();
        var assetQty = request.Quantity is > 0 ? request.Quantity.Value : request.Amount;

        goal.CurrentAmount += request.Amount;

        var tx = new FinancialTransaction
        {
            HouseholdId = user.HouseholdId,
            UserId = user.Id,
            CategoryId = savingsCategory.Id,
            SavingsGoalId = goal.Id,
            Type = TransactionType.Savings,
            Scope = TransactionScope.Shared,
            Title = string.IsNullOrWhiteSpace(request.Note) ? $"{goal.Title} ({assetType})" : request.Note.Trim(),
            Amount = request.Amount,
            AssetType = assetType,
            AssetQuantity = assetQty,
            TransactionDate = (request.Date ?? DateTime.Today).Date,
            PaymentMethod = "Havale/EFT"
        };

        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();

        return Ok(new { goal.Id, goal.CurrentAmount, message = "Birikim eklendi." });
    }

    [HttpPut("contributions/{txId:int}")]
    public async Task<IActionResult> UpdateContribution(int txId, [FromBody] UpdateSavingsContributionRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var tx = await _db.Transactions.FirstOrDefaultAsync(t =>
            t.Id == txId && t.HouseholdId == user.HouseholdId && t.Type == TransactionType.Savings);
        if (tx is null) return NotFound(new { message = "Birikim kaydı bulunamadı." });

        if (tx.SavingsGoalId.HasValue)
        {
            var goal = await _db.SavingsGoals.FirstOrDefaultAsync(g => g.Id == tx.SavingsGoalId.Value && g.HouseholdId == user.HouseholdId);
            if (goal is not null)
            {
                goal.CurrentAmount = Math.Max(0, goal.CurrentAmount - tx.Amount + request.Amount);
            }
        }

        var assetType = string.IsNullOrWhiteSpace(request.AssetType) ? (tx.AssetType ?? "TL") : request.AssetType.Trim();
        var assetQty = request.Quantity is > 0 ? request.Quantity.Value : request.Amount;

        tx.Amount = request.Amount;
        tx.AssetType = assetType;
        tx.AssetQuantity = assetQty;
        if (!string.IsNullOrWhiteSpace(request.Note))
            tx.Title = request.Note.Trim();
        if (request.Date.HasValue)
            tx.TransactionDate = request.Date.Value.Date;

        await _db.SaveChangesAsync();
        return Ok(new { message = "Birikim kaydı güncellendi." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var goal = await _db.SavingsGoals.FirstOrDefaultAsync(g => g.Id == id && g.HouseholdId == user.HouseholdId);
        if (goal is null) return NotFound();

        _db.SavingsGoals.Remove(goal);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Birikim hedefi silindi." });
    }
}

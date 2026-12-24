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
            .Select(g => new
            {
                g.Id,
                g.Title,
                g.TargetAmount,
                g.CurrentAmount,
                g.Quantity,
                g.AssetType,
                g.Color,
                g.TargetDate,
                percentage = g.TargetAmount > 0 ? Math.Round((double)(g.CurrentAmount / g.TargetAmount * 100), 1) : 0
            })
            .ToListAsync();

        return Ok(goals);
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

        goal.CurrentAmount += request.Amount;
        if (request.Quantity.HasValue && request.Quantity.Value > 0)
            goal.Quantity += request.Quantity.Value;
        else if (goal.AssetType == "TL" || goal.AssetType == "Fon")
            goal.Quantity += request.Amount;

        var tx = new FinancialTransaction
        {
            HouseholdId = user.HouseholdId,
            UserId = user.Id,
            CategoryId = savingsCategory.Id,
            SavingsGoalId = goal.Id,
            Type = TransactionType.Savings,
            Scope = TransactionScope.Shared,
            Title = string.IsNullOrWhiteSpace(request.Note) ? $"{goal.Title} Birikimi" : request.Note.Trim(),
            Amount = request.Amount,
            TransactionDate = (request.Date ?? DateTime.Today).Date,
            PaymentMethod = "Havale/EFT"
        };

        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();

        return Ok(new { goal.Id, goal.CurrentAmount, message = "Birikim eklendi." });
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

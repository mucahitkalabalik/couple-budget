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
public class BillsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public BillsController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var now = DateTime.Today;
        var bills = await _db.RecurringBills
            .Include(b => b.Category)
            .Where(b => b.HouseholdId == user.HouseholdId && b.IsActive)
            .OrderBy(b => b.DueDayOfMonth)
            .Select(b => new
            {
                b.Id,
                b.Title,
                b.ExpectedAmount,
                b.DueDayOfMonth,
                b.CategoryId,
                categoryName = b.Category != null ? b.Category.Name : "",
                categoryColor = b.Category != null ? b.Category.Color : "#6366f1",
                isPaidThisMonth = b.LastPaidYear == now.Year && b.LastPaidMonth == now.Month
            })
            .ToListAsync();

        return Ok(bills);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRecurringBillRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var cat = await _db.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.HouseholdId == user.HouseholdId);
        if (cat is null) return BadRequest(new { message = "Geçersiz kategori." });

        var bill = new RecurringBill
        {
            HouseholdId = user.HouseholdId,
            CategoryId = request.CategoryId,
            Title = request.Title.Trim(),
            ExpectedAmount = request.ExpectedAmount,
            DueDayOfMonth = request.DueDayOfMonth
        };

        _db.RecurringBills.Add(bill);
        await _db.SaveChangesAsync();

        return Ok(bill);
    }

    [HttpPost("{id:int}/pay")]
    public async Task<IActionResult> Pay(int id, [FromBody] PayRecurringBillRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var bill = await _db.RecurringBills.FirstOrDefaultAsync(b => b.Id == id && b.HouseholdId == user.HouseholdId);
        if (bill is null) return NotFound(new { message = "Sabit masraf bulunamadı." });

        var payDate = (request.PaidDate ?? DateTime.Today).Date;
        var amount = request.ActualAmount ?? bill.ExpectedAmount;

        bill.LastPaidYear = payDate.Year;
        bill.LastPaidMonth = payDate.Month;

        var tx = new FinancialTransaction
        {
            HouseholdId = user.HouseholdId,
            UserId = user.Id,
            CategoryId = bill.CategoryId,
            Type = TransactionType.FixedCost,
            Scope = TransactionScope.Shared,
            Title = bill.Title,
            Amount = amount,
            TransactionDate = payDate,
            PaymentMethod = request.PaymentMethod
        };

        _db.Transactions.Add(tx);
        await _db.SaveChangesAsync();

        return Ok(new { message = $"{bill.Title} ödendi olarak işaretlendi ve masraflara işlendi." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var bill = await _db.RecurringBills.FirstOrDefaultAsync(b => b.Id == id && b.HouseholdId == user.HouseholdId);
        if (bill is null) return NotFound();

        _db.RecurringBills.Remove(bill);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Sabit masraf silindi." });
    }
}

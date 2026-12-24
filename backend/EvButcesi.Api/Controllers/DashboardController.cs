using EvButcesi.Api.Data;
using EvButcesi.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EvButcesi.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? year, [FromQuery] int? month, [FromQuery] string scope = "all")
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var targetYear = year ?? DateTime.Today.Year;
        var targetMonth = month ?? DateTime.Today.Month;
        var monthStart = new DateTime(targetYear, targetMonth, 1);
        var monthEnd = monthStart.AddMonths(1);

        var household = await _db.Households
            .Include(h => h.Members)
            .FirstOrDefaultAsync(h => h.Id == user.HouseholdId);

        if (household is null) return NotFound();

        var baseQuery = _db.Transactions
            .Include(t => t.Category)
            .Include(t => t.User)
            .Where(t => t.HouseholdId == user.HouseholdId);

        if (scope == "shared")
            baseQuery = baseQuery.Where(t => t.Scope == TransactionScope.Shared);
        else if (scope == "mine")
            baseQuery = baseQuery.Where(t => t.UserId == user.Id);

        var monthTx = await baseQuery
            .Where(t => t.TransactionDate >= monthStart && t.TransactionDate < monthEnd)
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.Id)
            .ToListAsync();

        var totalIncome = monthTx.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        var totalExpense = monthTx.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);
        var totalFixedCost = monthTx.Where(t => t.Type == TransactionType.FixedCost).Sum(t => t.Amount);
        var totalSavings = monthTx.Where(t => t.Type == TransactionType.Savings).Sum(t => t.Amount);
        var totalOutflow = totalExpense + totalFixedCost;
        var netRemaining = totalIncome - totalOutflow - totalSavings;

        var partnerBreakdown = household.Members.Select(m => new
        {
            userId = m.Id,
            displayName = m.DisplayName,
            avatarColor = m.AvatarColor,
            income = monthTx.Where(t => t.UserId == m.Id && t.Type == TransactionType.Income).Sum(t => t.Amount),
            expense = monthTx.Where(t => t.UserId == m.Id && t.Type == TransactionType.Expense).Sum(t => t.Amount),
            fixedCost = monthTx.Where(t => t.UserId == m.Id && t.Type == TransactionType.FixedCost).Sum(t => t.Amount),
            savings = monthTx.Where(t => t.UserId == m.Id && t.Type == TransactionType.Savings).Sum(t => t.Amount)
        });

        // Eşler arası ortak harcama + masraf dengesi
        var sharedOutflows = monthTx
            .Where(t => t.Scope == TransactionScope.Shared && (t.Type == TransactionType.Expense || t.Type == TransactionType.FixedCost))
            .ToList();
        var totalSharedOutflow = sharedOutflows.Sum(t => t.Amount);
        var sharedBalance = household.Members.Select(m =>
        {
            var paid = sharedOutflows.Where(t => t.UserId == m.Id).Sum(t => t.Amount);
            return new
            {
                userId = m.Id,
                displayName = m.DisplayName,
                avatarColor = m.AvatarColor,
                paid,
                percentage = totalSharedOutflow > 0 ? Math.Round((double)(paid / totalSharedOutflow * 100), 1) : 0
            };
        }).ToList();

        var categoryBreakdown = monthTx
            .Where(t => t.Type == TransactionType.Expense || t.Type == TransactionType.FixedCost)
            .GroupBy(t => new { t.CategoryId, Name = t.Category?.Name ?? "Diğer", Color = t.Category?.Color ?? "#64748b", t.Type })
            .Select(g => new
            {
                categoryId = g.Key.CategoryId,
                name = g.Key.Name,
                color = g.Key.Color,
                type = g.Key.Type.ToString(),
                amount = g.Sum(x => x.Amount)
            })
            .OrderByDescending(x => x.amount)
            .ToList();

        // Kategori bazlı limit takibi
        var limitedCategories = await _db.Categories
            .Where(c => c.HouseholdId == user.HouseholdId && c.MonthlyLimit != null && c.MonthlyLimit > 0)
            .ToListAsync();

        var categoryLimits = limitedCategories.Select(c =>
        {
            var spent = monthTx.Where(t => t.CategoryId == c.Id).Sum(t => t.Amount);
            var limit = c.MonthlyLimit ?? 0m;
            var pct = limit > 0 ? Math.Round((double)(spent / limit * 100), 1) : 0;
            return new
            {
                categoryId = c.Id,
                name = c.Name,
                color = c.Color,
                spent,
                limit,
                percentage = pct
            };
        }).OrderByDescending(x => x.percentage).ToList();

        // Son 6 aylık trend
        var trendStart = monthStart.AddMonths(-5);
        var trendTx = await baseQuery
            .Where(t => t.TransactionDate >= trendStart && t.TransactionDate < monthEnd)
            .ToListAsync();

        var trCulture = new CultureInfo("tr-TR");
        var monthlyTrend = Enumerable.Range(0, 6).Select(offset =>
        {
            var dt = trendStart.AddMonths(offset);
            var next = dt.AddMonths(1);
            var slice = trendTx.Where(t => t.TransactionDate >= dt && t.TransactionDate < next).ToList();
            return new
            {
                year = dt.Year,
                month = dt.Month,
                label = dt.ToString("MMM yy", trCulture),
                income = slice.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
                expense = slice.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount),
                fixedCost = slice.Where(t => t.Type == TransactionType.FixedCost).Sum(t => t.Amount),
                savings = slice.Where(t => t.Type == TransactionType.Savings).Sum(t => t.Amount)
            };
        });

        var goals = await _db.SavingsGoals
            .Where(g => g.HouseholdId == user.HouseholdId)
            .ToListAsync();

        var now = DateTime.Today;
        var activeBills = await _db.RecurringBills
            .Where(b => b.HouseholdId == user.HouseholdId && b.IsActive)
            .ToListAsync();

        var unpaidBills = activeBills
            .Where(b => !(b.LastPaidYear == now.Year && b.LastPaidMonth == now.Month))
            .ToList();

        // Gelecek ay sabit + taksit yükü
        var nextMonthStart = monthStart.AddMonths(1);
        var nextMonthEnd = nextMonthStart.AddMonths(1);
        var nextMonthInstallments = await _db.Transactions
            .Where(t => t.HouseholdId == user.HouseholdId &&
                        t.InstallmentTotal > 1 &&
                        t.TransactionDate >= nextMonthStart &&
                        t.TransactionDate < nextMonthEnd)
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;

        var recurringMonthlyTotal = activeBills.Sum(b => b.ExpectedAmount);

        // Acil Durum Güvence Sayacı ("Kaç Ay Dayanırız?")
        var threeMonthsAgo = monthStart.AddMonths(-2);
        var recentOutflows = await _db.Transactions
            .Where(t => t.HouseholdId == user.HouseholdId &&
                        (t.Type == TransactionType.Expense || t.Type == TransactionType.FixedCost) &&
                        t.TransactionDate >= threeMonthsAgo &&
                        t.TransactionDate < monthEnd)
            .ToListAsync();

        var activeMonthsCount = Math.Max(1, recentOutflows
            .Select(t => new { t.TransactionDate.Year, t.TransactionDate.Month })
            .Distinct()
            .Count());

        var avgMonthlyBurn = recentOutflows.Sum(t => t.Amount) / activeMonthsCount;
        if (avgMonthlyBurn <= 0) avgMonthlyBurn = recurringMonthlyTotal > 0 ? recurringMonthlyTotal : household.MonthlySpendingLimit;

        var totalSavedPortfolio = goals.Sum(g => g.CurrentAmount);
        double totalMonthsRunway = avgMonthlyBurn > 0 ? (double)(totalSavedPortfolio / avgMonthlyBurn) : 0;
        int runwayMonths = (int)Math.Floor(totalMonthsRunway);
        int runwayDays = (int)Math.Round((totalMonthsRunway - runwayMonths) * 30);
        if (runwayDays == 30) { runwayMonths++; runwayDays = 0; }

        return Ok(new
        {
            period = new { year = targetYear, month = targetMonth },
            summary = new
            {
                totalIncome,
                totalExpense,
                totalFixedCost,
                totalSavings,
                totalOutflow,
                netRemaining,
                monthlySpendingLimit = household.MonthlySpendingLimit
            },
            partnerBreakdown,
            sharedBalance = new
            {
                totalSharedOutflow,
                members = sharedBalance
            },
            categoryBreakdown,
            categoryLimits,
            monthlyTrend,
            savingsOverview = new
            {
                totalSaved = goals.Sum(g => g.CurrentAmount),
                totalTarget = goals.Sum(g => g.TargetAmount),
                goalCount = goals.Count
            },
            billsOverview = new
            {
                unpaidCount = unpaidBills.Count,
                unpaidTotal = unpaidBills.Sum(b => b.ExpectedAmount)
            },
            nextMonthLoad = new
            {
                installmentsTotal = nextMonthInstallments,
                recurringBillsTotal = recurringMonthlyTotal,
                combinedTotal = nextMonthInstallments + recurringMonthlyTotal
            },
            emergencyRunway = new
            {
                totalSaved = totalSavedPortfolio,
                avgMonthlyBurn = Math.Round(avgMonthlyBurn, 0),
                months = runwayMonths,
                days = runwayDays
            },
            recentTransactions = monthTx.Take(8).Select(t => new
            {
                t.Id,
                t.Title,
                t.Amount,
                type = t.Type.ToString(),
                scope = t.Scope.ToString(),
                t.TransactionDate,
                t.PaymentMethod,
                t.InstallmentIndex,
                t.InstallmentTotal,
                categoryName = t.Category?.Name,
                categoryColor = t.Category?.Color,
                ownerName = t.User?.DisplayName,
                ownerColor = t.User?.AvatarColor
            })
        });
    }

    [HttpGet("annual")]
    public async Task<IActionResult> Annual([FromQuery] int? year)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var targetYear = year ?? DateTime.Today.Year;
        var yearStart = new DateTime(targetYear, 1, 1);
        var yearEnd = yearStart.AddYears(1);

        var txList = await _db.Transactions
            .Where(t => t.HouseholdId == user.HouseholdId && t.TransactionDate >= yearStart && t.TransactionDate < yearEnd)
            .ToListAsync();

        var trCulture = new CultureInfo("tr-TR");
        decimal cumulativeSavings = 0m;

        var months = Enumerable.Range(1, 12).Select(m =>
        {
            var mStart = new DateTime(targetYear, m, 1);
            var mEnd = mStart.AddMonths(1);
            var slice = txList.Where(t => t.TransactionDate >= mStart && t.TransactionDate < mEnd).ToList();
            var income = slice.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
            var outflow = slice.Where(t => t.Type == TransactionType.Expense || t.Type == TransactionType.FixedCost).Sum(t => t.Amount);
            var savings = slice.Where(t => t.Type == TransactionType.Savings).Sum(t => t.Amount);
            cumulativeSavings += savings;

            return new
            {
                month = m,
                label = mStart.ToString("MMM", trCulture),
                income,
                outflow,
                savings,
                cumulativeSavings
            };
        }).ToList();

        var totalIncome = months.Sum(x => x.income);
        var totalOutflow = months.Sum(x => x.outflow);
        var totalSavings = months.Sum(x => x.savings);
        var savingsRate = totalIncome > 0 ? Math.Round((double)(totalSavings / totalIncome * 100), 1) : 0;

        var totalPortfolio = await _db.SavingsGoals
            .Where(g => g.HouseholdId == user.HouseholdId)
            .SumAsync(g => (decimal?)g.CurrentAmount) ?? 0m;

        return Ok(new
        {
            year = targetYear,
            totals = new
            {
                totalIncome,
                totalOutflow,
                totalSavings,
                savingsRate,
                totalPortfolio
            },
            months
        });
    }
}

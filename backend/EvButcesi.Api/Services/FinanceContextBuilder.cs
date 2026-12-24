using System.Globalization;
using System.Text;
using EvButcesi.Api.Data;
using EvButcesi.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EvButcesi.Api.Services;

/// <summary>
/// Hanenin finans verisini Gemini'ye gönderilecek kısa ve okunur bir metne dönüştürür.
/// </summary>
public class FinanceContextBuilder
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly AppDbContext _db;

    public FinanceContextBuilder(AppDbContext db)
    {
        _db = db;
    }

    private static string Money(decimal v) => v.ToString("N0", Tr) + " TL";

    private static string TypeName(TransactionType t) => t switch
    {
        TransactionType.Income => "Gelir",
        TransactionType.Expense => "Harcama",
        TransactionType.FixedCost => "Sabit Masraf",
        TransactionType.Savings => "Birikim",
        _ => "Diğer"
    };

    public async Task<string> BuildAsync(int householdId, int year, int month, CancellationToken ct = default)
    {
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var prevStart = monthStart.AddMonths(-1);
        var trendStart = monthStart.AddMonths(-5);

        var household = await _db.Households
            .Include(h => h.Members)
            .FirstAsync(h => h.Id == householdId, ct);

        var txs = await _db.Transactions
            .Include(t => t.Category)
            .Include(t => t.User)
            .Where(t => t.HouseholdId == householdId && t.TransactionDate >= trendStart && t.TransactionDate < monthEnd)
            .OrderBy(t => t.TransactionDate)
            .ToListAsync(ct);

        var goals = await _db.SavingsGoals.Where(g => g.HouseholdId == householdId).ToListAsync(ct);
        var bills = await _db.RecurringBills.Include(b => b.Category)
            .Where(b => b.HouseholdId == householdId && b.IsActive).ToListAsync(ct);
        var shopping = await _db.ShoppingItems
            .Where(s => s.HouseholdId == householdId && !s.IsPurchased).ToListAsync(ct);
        var limitCats = await _db.Categories
            .Where(c => c.HouseholdId == householdId && c.MonthlyLimit != null && c.MonthlyLimit > 0).ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine($"HANE: {household.Name}");
        sb.AppendLine($"ÜYELER: {string.Join(", ", household.Members.Select(m => m.DisplayName))}");
        sb.AppendLine($"AYLIK HARCAMA+MASRAF LİMİTİ: {Money(household.MonthlySpendingLimit)}");
        sb.AppendLine();

        void AppendMonth(string label, DateTime start, DateTime end)
        {
            var slice = txs.Where(t => t.TransactionDate >= start && t.TransactionDate < end).ToList();
            sb.AppendLine($"=== {label} ({start.ToString("MMMM yyyy", Tr)}) ===");
            if (slice.Count == 0)
            {
                sb.AppendLine("Kayıt yok.");
                sb.AppendLine();
                return;
            }

            foreach (var type in new[] { TransactionType.Income, TransactionType.Expense, TransactionType.FixedCost, TransactionType.Savings })
                sb.AppendLine($"{TypeName(type)} toplamı: {Money(slice.Where(t => t.Type == type).Sum(t => t.Amount))}");

            sb.AppendLine("Kategori bazında harcama+masraf:");
            foreach (var g in slice.Where(t => t.Type is TransactionType.Expense or TransactionType.FixedCost)
                         .GroupBy(t => t.Category?.Name ?? "Diğer")
                         .OrderByDescending(g => g.Sum(x => x.Amount)))
                sb.AppendLine($"- {g.Key}: {Money(g.Sum(x => x.Amount))} ({g.Count()} işlem)");

            sb.AppendLine("Kişi bazında harcama+masraf:");
            foreach (var g in slice.Where(t => t.Type is TransactionType.Expense or TransactionType.FixedCost)
                         .GroupBy(t => t.User?.DisplayName ?? "?"))
                sb.AppendLine($"- {g.Key}: {Money(g.Sum(x => x.Amount))}");
            sb.AppendLine();
        }

        AppendMonth("SEÇİLİ AY", monthStart, monthEnd);
        AppendMonth("ÖNCEKİ AY", prevStart, monthStart);

        sb.AppendLine("=== SON 6 AY ÖZETİ ===");
        for (int i = 0; i < 6; i++)
        {
            var s = trendStart.AddMonths(i);
            var e = s.AddMonths(1);
            var slice = txs.Where(t => t.TransactionDate >= s && t.TransactionDate < e).ToList();
            sb.AppendLine($"{s.ToString("MMM yyyy", Tr)}: Gelir {Money(slice.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount))}, " +
                          $"Gider {Money(slice.Where(t => t.Type is TransactionType.Expense or TransactionType.FixedCost).Sum(t => t.Amount))}, " +
                          $"Birikim {Money(slice.Where(t => t.Type == TransactionType.Savings).Sum(t => t.Amount))}");
        }
        sb.AppendLine();

        if (limitCats.Count > 0)
        {
            sb.AppendLine("=== KATEGORİ LİMİTLERİ (SEÇİLİ AY) ===");
            foreach (var c in limitCats)
            {
                var spent = txs.Where(t => t.CategoryId == c.Id && t.TransactionDate >= monthStart && t.TransactionDate < monthEnd).Sum(t => t.Amount);
                sb.AppendLine($"- {c.Name}: {Money(spent)} / limit {Money(c.MonthlyLimit ?? 0)}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("=== BİRİKİM HEDEFLERİ ===");
        if (goals.Count == 0) sb.AppendLine("Hedef yok.");
        foreach (var g in goals)
        {
            var holdings = txs.Where(t => t.SavingsGoalId == g.Id && t.AssetType != null && t.AssetQuantity > 0)
                .GroupBy(t => t.AssetType!)
                .Select(x => $"{x.Sum(y => y.AssetQuantity ?? 0).ToString("0.##", Tr)} {x.Key}");
            var holdingText = string.Join(", ", holdings);
            sb.AppendLine($"- {g.Title}: {Money(g.CurrentAmount)} / hedef {Money(g.TargetAmount)}" +
                          (string.IsNullOrEmpty(holdingText) ? "" : $" (eklenen varlıklar: {holdingText})"));
        }
        sb.AppendLine();

        sb.AppendLine("=== SABİT FATURALAR ===");
        if (bills.Count == 0) sb.AppendLine("Yok.");
        var now = DateTime.Today;
        foreach (var b in bills)
        {
            var paid = b.LastPaidYear == now.Year && b.LastPaidMonth == now.Month;
            sb.AppendLine($"- {b.Title}: {Money(b.ExpectedAmount)}, her ayın {b.DueDayOfMonth}. günü, bu ay {(paid ? "ödendi" : "ödenmedi")}");
        }
        sb.AppendLine();

        if (shopping.Count > 0)
        {
            sb.AppendLine("=== ALINACAKLAR LİSTESİ ===");
            foreach (var s in shopping)
                sb.AppendLine($"- {s.Title}: tahmini {Money(s.EstimatedAmount)} ({s.Priority} öncelik)");
            sb.AppendLine();
        }

        sb.AppendLine("=== SEÇİLİ VE ÖNCEKİ AY İŞLEM LİSTESİ (Tarih | Tür | Kategori | Açıklama | Tutar | Kişi | Kapsam) ===");
        var detail = txs.Where(t => t.TransactionDate >= prevStart && t.TransactionDate < monthEnd)
            .OrderByDescending(t => t.TransactionDate)
            .Take(150);
        foreach (var t in detail)
        {
            var title = t.Title.Length > 60 ? t.Title[..60] : t.Title;
            sb.AppendLine($"{t.TransactionDate:yyyy-MM-dd} | {TypeName(t.Type)} | {t.Category?.Name ?? "-"} | {title} | {Money(t.Amount)} | {t.User?.DisplayName ?? "-"} | {(t.Scope == TransactionScope.Shared ? "Ortak" : "Kişisel")}");
        }

        return sb.ToString();
    }
}

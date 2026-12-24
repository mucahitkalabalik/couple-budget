using ClosedXML.Excel;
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
public class TransactionsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public TransactionsController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] TransactionType? type,
        [FromQuery] TransactionScope? scope,
        [FromQuery] string? userId,
        [FromQuery] int? categoryId,
        [FromQuery] string? search)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var query = _db.Transactions
            .Include(t => t.Category)
            .Include(t => t.User)
            .Include(t => t.SavingsGoal)
            .Where(t => t.HouseholdId == user.HouseholdId);

        if (year.HasValue && month.HasValue)
        {
            var start = new DateTime(year.Value, month.Value, 1);
            var end = start.AddMonths(1);
            query = query.Where(t => t.TransactionDate >= start && t.TransactionDate < end);
        }

        if (type.HasValue) query = query.Where(t => t.Type == type.Value);
        if (scope.HasValue) query = query.Where(t => t.Scope == scope.Value);
        if (!string.IsNullOrWhiteSpace(userId)) query = query.Where(t => t.UserId == userId);
        if (categoryId.HasValue) query = query.Where(t => t.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(t => t.Title.ToLower().Contains(s) || (t.Notes != null && t.Notes.ToLower().Contains(s)));
        }

        var items = await query
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.Id)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.Notes,
                t.Amount,
                type = t.Type.ToString(),
                scope = t.Scope.ToString(),
                t.TransactionDate,
                t.PaymentMethod,
                t.InstallmentIndex,
                t.InstallmentTotal,
                t.CategoryId,
                categoryName = t.Category != null ? t.Category.Name : "",
                categoryColor = t.Category != null ? t.Category.Color : "#64748b",
                t.SavingsGoalId,
                savingsGoalTitle = t.SavingsGoal != null ? t.SavingsGoal.Title : null,
                t.UserId,
                ownerName = t.User != null ? t.User.DisplayName : "",
                ownerColor = t.User != null ? t.User.AvatarColor : "#0ea5e9"
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTransactionRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId && c.HouseholdId == user.HouseholdId);
        if (category is null)
            return BadRequest(new { message = "Geçersiz kategori." });

        SavingsGoal? goal = null;
        if (request.Type == TransactionType.Savings && request.SavingsGoalId.HasValue)
        {
            goal = await _db.SavingsGoals.FirstOrDefaultAsync(g => g.Id == request.SavingsGoalId.Value && g.HouseholdId == user.HouseholdId);
            if (goal is null)
                return BadRequest(new { message = "Geçersiz birikim hedefi." });

            goal.CurrentAmount += request.Amount;
        }

        int installments = (request.Type == TransactionType.Expense || request.Type == TransactionType.FixedCost)
            ? Math.Clamp(request.InstallmentCount, 1, 36)
            : 1;

        var baseAmount = Math.Round(request.Amount / installments, 2);
        var remainder = request.Amount - (baseAmount * installments);

        for (int i = 0; i < installments; i++)
        {
            var instAmount = i == installments - 1 ? baseAmount + remainder : baseAmount;
            var title = installments > 1
                ? $"{request.Title.Trim()} ({i + 1}/{installments} Taksit)"
                : request.Title.Trim();

            var tx = new FinancialTransaction
            {
                HouseholdId = user.HouseholdId,
                UserId = user.Id,
                CategoryId = request.CategoryId,
                SavingsGoalId = goal?.Id,
                Type = request.Type,
                Scope = request.Scope,
                Title = title,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                Amount = instAmount,
                TransactionDate = request.TransactionDate.Date.AddMonths(i),
                PaymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Kart" : request.PaymentMethod.Trim(),
                InstallmentIndex = i + 1,
                InstallmentTotal = installments
            };

            _db.Transactions.Add(tx);
        }

        await _db.SaveChangesAsync();
        return Ok(new { message = installments > 1 ? $"{installments} taksit olarak kaydedildi." : "Kayıt eklendi." });
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel([FromQuery] int? year, [FromQuery] int? month)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var query = _db.Transactions
            .Include(t => t.Category)
            .Include(t => t.User)
            .Where(t => t.HouseholdId == user.HouseholdId);

        if (year.HasValue && month.HasValue)
        {
            var start = new DateTime(year.Value, month.Value, 1);
            var end = start.AddMonths(1);
            query = query.Where(t => t.TransactionDate >= start && t.TransactionDate < end);
        }

        var rows = await query.OrderByDescending(t => t.TransactionDate).ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("İşlemler");
        string[] headers = ["Tarih", "Açıklama", "Tür", "Kategori", "Kişi", "Kapsam", "Ödeme Yöntemi", "Taksit", "Tutar (TL)", "Not"];
        for (int c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#059669");
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (int r = 0; r < rows.Count; r++)
        {
            var tx = rows[r];
            int rowIdx = r + 2;
            ws.Cell(rowIdx, 1).Value = tx.TransactionDate.ToString("yyyy-MM-dd");
            ws.Cell(rowIdx, 2).Value = tx.Title;
            ws.Cell(rowIdx, 3).Value = tx.Type switch
            {
                TransactionType.Income => "Gelir",
                TransactionType.Expense => "Harcama",
                TransactionType.FixedCost => "Sabit Masraf",
                TransactionType.Savings => "Birikim",
                _ => ""
            };
            ws.Cell(rowIdx, 4).Value = tx.Category?.Name ?? "";
            ws.Cell(rowIdx, 5).Value = tx.User?.DisplayName ?? "";
            ws.Cell(rowIdx, 6).Value = tx.Scope == TransactionScope.Shared ? "Ortak" : "Kişisel";
            ws.Cell(rowIdx, 7).Value = tx.PaymentMethod;
            ws.Cell(rowIdx, 8).Value = tx.InstallmentTotal > 1 ? $"{tx.InstallmentIndex}/{tx.InstallmentTotal}" : "-";
            ws.Cell(rowIdx, 9).Value = tx.Amount;
            ws.Cell(rowIdx, 9).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(rowIdx, 10).Value = tx.Notes ?? "";
        }

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var fileName = year.HasValue && month.HasValue
            ? $"EvButcesi_{year}_{month:D2}.xlsx"
            : "EvButcesi_Tum_Islemler.xlsx";

        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpPost("import")]
    public async Task<IActionResult> ImportStatement([FromForm] IFormFile file)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Lütfen bir Excel (.xlsx) veya CSV dosyası seçin." });

        var categories = await _db.Categories.Where(c => c.HouseholdId == user.HouseholdId).ToListAsync();
        var defaultIncomeCat = categories.FirstOrDefault(c => c.Type == TransactionType.Income) ?? categories.First();
        var defaultExpenseCat = categories.FirstOrDefault(c => c.Type == TransactionType.Expense) ?? categories.First();

        var imported = new List<FinancialTransaction>();
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var tr = new CultureInfo("tr-TR");

        if (ext == ".xlsx")
        {
            using var stream = file.OpenReadStream();
            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheets.First();
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;

            for (int r = 2; r <= lastRow; r++)
            {
                var dateText = ws.Cell(r, 1).GetString().Trim();
                var title = ws.Cell(r, 2).GetString().Trim();
                var amountCell = ws.Cell(r, 3);

                if (string.IsNullOrWhiteSpace(title)) continue;
                if (!TryParseDate(dateText, ws.Cell(r, 1), out var dt)) dt = DateTime.Today;
                if (!TryParseAmount(amountCell.GetString(), amountCell, tr, out var rawAmount) || rawAmount == 0) continue;

                imported.Add(BuildImportedTransaction(user, categories, defaultIncomeCat, defaultExpenseCat, dt, title, rawAmount));
            }
        }
        else if (ext == ".csv")
        {
            using var reader = new StreamReader(file.OpenReadStream());
            bool first = true;
            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();
                if (first) { first = false; continue; }
                if (string.IsNullOrWhiteSpace(line)) continue;

                var sep = line.Contains(';') ? ';' : ',';
                var cols = line.Split(sep);
                if (cols.Length < 3) continue;

                var dateText = cols[0].Trim().Trim('"');
                var title = cols[1].Trim().Trim('"');
                var amtText = cols[2].Trim().Trim('"');

                if (string.IsNullOrWhiteSpace(title)) continue;
                if (!DateTime.TryParse(dateText, tr, DateTimeStyles.None, out var dt) &&
                    !DateTime.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                    dt = DateTime.Today;

                if (!decimal.TryParse(amtText.Replace("TL", "").Replace("₺", "").Trim(), NumberStyles.Any, tr, out var rawAmount) &&
                    !decimal.TryParse(amtText.Replace("TL", "").Replace("₺", "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out rawAmount))
                    continue;

                if (rawAmount == 0) continue;
                imported.Add(BuildImportedTransaction(user, categories, defaultIncomeCat, defaultExpenseCat, dt, title, rawAmount));
            }
        }
        else
        {
            return BadRequest(new { message = "Sadece .xlsx veya .csv dosyaları desteklenir." });
        }

        if (imported.Count == 0)
            return BadRequest(new { message = "Dosyadan içe aktarılacak uygun satır bulunamadı. (Sütun sırası: Tarih, Açıklama, Tutar)" });

        _db.Transactions.AddRange(imported);
        await _db.SaveChangesAsync();

        return Ok(new { count = imported.Count, message = $"{imported.Count} adet işlem başarıyla içe aktarıldı." });
    }

    private static bool TryParseDate(string text, IXLCell cell, out DateTime dt)
    {
        if (cell.DataType == XLDataType.DateTime)
        {
            dt = cell.GetDateTime();
            return true;
        }
        return DateTime.TryParse(text, new CultureInfo("tr-TR"), DateTimeStyles.None, out dt)
            || DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
    }

    private static bool TryParseAmount(string text, IXLCell cell, CultureInfo tr, out decimal amount)
    {
        if (cell.DataType == XLDataType.Number)
        {
            amount = (decimal)cell.GetDouble();
            return true;
        }
        var clean = text.Replace("TL", "").Replace("₺", "").Trim();
        return decimal.TryParse(clean, NumberStyles.Any, tr, out amount)
            || decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out amount);
    }

    private static FinancialTransaction BuildImportedTransaction(
        ApplicationUser user,
        List<Category> categories,
        Category defaultIncome,
        Category defaultExpense,
        DateTime dt,
        string title,
        decimal rawAmount)
    {
        bool isIncome = rawAmount > 0;
        var absAmount = Math.Abs(rawAmount);
        var lower = title.ToLower(new CultureInfo("tr-TR"));

        Category matchedCat = isIncome ? defaultIncome : defaultExpense;
        if (!isIncome)
        {
            if (lower.Contains("migros") || lower.Contains("bim") || lower.Contains("a101") || lower.Contains("şok") || lower.Contains("market") || lower.Contains("carrefour"))
                matchedCat = categories.FirstOrDefault(c => c.Name.Contains("Market")) ?? defaultExpense;
            else if (lower.Contains("kira") || lower.Contains("aidat"))
                matchedCat = categories.FirstOrDefault(c => c.Name.Contains("Kira")) ?? defaultExpense;
            else if (lower.Contains("elektrik") || lower.Contains("su ") || lower.Contains("igdaş") || lower.Contains("doğalgaz") || lower.Contains("turkcell") || lower.Contains("vodafone") || lower.Contains("internet"))
                matchedCat = categories.FirstOrDefault(c => c.Type == TransactionType.FixedCost) ?? defaultExpense;
            else if (lower.Contains("opet") || lower.Contains("shell") || lower.Contains("bp") || lower.Contains("yakıt") || lower.Contains("uber") || lower.Contains("martı"))
                matchedCat = categories.FirstOrDefault(c => c.Name.Contains("Ulaşım")) ?? defaultExpense;
            else if (lower.Contains("yemek") || lower.Contains("restoran") || lower.Contains("cafe") || lower.Contains("kahve") || lower.Contains("getir") || lower.Contains("yemeksepeti"))
                matchedCat = categories.FirstOrDefault(c => c.Name.Contains("Yeme")) ?? defaultExpense;
        }

        return new FinancialTransaction
        {
            HouseholdId = user.HouseholdId,
            UserId = user.Id,
            CategoryId = matchedCat.Id,
            Type = matchedCat.Type,
            Scope = TransactionScope.Shared,
            Title = title.Length > 150 ? title[..150] : title,
            Amount = absAmount,
            TransactionDate = dt.Date,
            PaymentMethod = "Kart",
            Notes = "Ekstreden içe aktarıldı"
        };
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var tx = await _db.Transactions.FirstOrDefaultAsync(t => t.Id == id && t.HouseholdId == user.HouseholdId);
        if (tx is null) return NotFound(new { message = "Kayıt bulunamadı." });

        if (tx.Type == TransactionType.Savings && tx.SavingsGoalId.HasValue)
        {
            var goal = await _db.SavingsGoals.FirstOrDefaultAsync(g => g.Id == tx.SavingsGoalId.Value);
            if (goal is not null)
                goal.CurrentAmount = Math.Max(0, goal.CurrentAmount - tx.Amount);
        }

        _db.Transactions.Remove(tx);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Kayıt silindi." });
    }
}

using EvButcesi.Api.Data;
using EvButcesi.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EvButcesi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _db;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        AppDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        if (User.Identity?.IsAuthenticated != true)
            return Unauthorized(new { message = "Oturum açılmadı." });

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Unauthorized(new { message = "Kullanıcı bulunamadı." });

        var household = await _db.Households
            .Include(h => h.Members)
            .FirstOrDefaultAsync(h => h.Id == user.HouseholdId);

        if (household is null)
            return NotFound(new { message = "Hane bulunamadı." });

        return Ok(new
        {
            user = new
            {
                user.Id,
                user.Email,
                user.DisplayName,
                user.AvatarColor,
                user.HouseholdId
            },
            household = new
            {
                household.Id,
                household.Name,
                household.InviteCode,
                household.MonthlySpendingLimit,
                members = household.Members.Select(m => new
                {
                    m.Id,
                    m.DisplayName,
                    m.Email,
                    m.AvatarColor
                })
            }
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });

        var result = await _signInManager.PasswordSignInAsync(user, request.Password, request.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
            return Unauthorized(new { message = result.IsLockedOut ? "Çok fazla hatalı deneme. Lütfen biraz bekleyin." : "E-posta veya şifre hatalı." });

        return await Me();
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (existing is not null)
            return BadRequest(new { message = "Bu e-posta adresi zaten kayıtlı." });

        Household? household = null;
        bool isNewHousehold = false;

        if (!string.IsNullOrWhiteSpace(request.InviteCode))
        {
            var code = request.InviteCode.Trim().ToUpperInvariant();
            household = await _db.Households.FirstOrDefaultAsync(h => h.InviteCode == code);
            if (household is null)
                return BadRequest(new { message = "Davet kodu geçersiz. Lütfen eşinizin paylaştığı kodu kontrol edin." });
        }
        else
        {
            isNewHousehold = true;
            household = new Household
            {
                Name = string.IsNullOrWhiteSpace(request.HouseholdName) ? "Ev Bütçemiz" : request.HouseholdName.Trim(),
                InviteCode = $"EV{Random.Shared.Next(100000, 999999)}",
                MonthlySpendingLimit = 35000m
            };
            _db.Households.Add(household);
            await _db.SaveChangesAsync();
        }

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            EmailConfirmed = true,
            DisplayName = request.DisplayName.Trim(),
            AvatarColor = request.AvatarColor,
            HouseholdId = household.Id
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            if (isNewHousehold)
            {
                _db.Households.Remove(household);
                await _db.SaveChangesAsync();
            }
            return BadRequest(new { message = string.Join(" ", createResult.Errors.Select(e => e.Description)) });
        }

        if (isNewHousehold)
        {
            _db.Categories.AddRange(
                new Category { HouseholdId = household.Id, Name = "Maaş", Type = TransactionType.Income, Icon = "Briefcase", Color = "#10b981", IsDefault = true },
                new Category { HouseholdId = household.Id, Name = "Ek Gelir", Type = TransactionType.Income, Icon = "TrendingUp", Color = "#059669", IsDefault = true },
                new Category { HouseholdId = household.Id, Name = "Market & Mutfak", Type = TransactionType.Expense, Icon = "ShoppingCart", Color = "#f97316", IsDefault = true },
                new Category { HouseholdId = household.Id, Name = "Yeme & İçme", Type = TransactionType.Expense, Icon = "Utensils", Color = "#ef4444", IsDefault = true },
                new Category { HouseholdId = household.Id, Name = "Ulaşım", Type = TransactionType.Expense, Icon = "Car", Color = "#3b82f6", IsDefault = true },
                new Category { HouseholdId = household.Id, Name = "Kira & Aidat", Type = TransactionType.FixedCost, Icon = "Home", Color = "#6366f1", IsDefault = true },
                new Category { HouseholdId = household.Id, Name = "Faturalar", Type = TransactionType.FixedCost, Icon = "Zap", Color = "#f59e0b", IsDefault = true },
                new Category { HouseholdId = household.Id, Name = "Altın / Döviz", Type = TransactionType.Savings, Icon = "Coins", Color = "#eab308", IsDefault = true },
                new Category { HouseholdId = household.Id, Name = "Vadeli / Fon", Type = TransactionType.Savings, Icon = "PiggyBank", Color = "#10b981", IsDefault = true }
            );
            await _db.SaveChangesAsync();
        }

        await _signInManager.SignInAsync(user, isPersistent: true);
        return await Me();
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return Ok(new { message = "Çıkış yapıldı." });
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        user.DisplayName = request.DisplayName.Trim();
        if (!string.IsNullOrWhiteSpace(request.AvatarColor))
            user.AvatarColor = request.AvatarColor.Trim();

        await _userManager.UpdateAsync(user);

        var household = await _db.Households.FirstOrDefaultAsync(h => h.Id == user.HouseholdId);
        if (household is not null)
        {
            if (!string.IsNullOrWhiteSpace(request.HouseholdName))
                household.Name = request.HouseholdName.Trim();
            if (request.MonthlySpendingLimit.HasValue && request.MonthlySpendingLimit.Value > 0)
                household.MonthlySpendingLimit = request.MonthlySpendingLimit.Value;

            await _db.SaveChangesAsync();
        }

        return await Me();
    }

    [Authorize]
    [HttpPost("reset-data")]
    public async Task<IActionResult> ResetData()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var hid = user.HouseholdId;
        await _db.Transactions.Where(t => t.HouseholdId == hid).ExecuteDeleteAsync();
        await _db.ShoppingItems.Where(s => s.HouseholdId == hid).ExecuteDeleteAsync();
        await _db.RecurringBills.Where(b => b.HouseholdId == hid).ExecuteDeleteAsync();
        await _db.SavingsGoals.Where(g => g.HouseholdId == hid).ExecuteDeleteAsync();

        return Ok(new { message = "Tüm finansal verileriniz sıfırlandı." });
    }
}

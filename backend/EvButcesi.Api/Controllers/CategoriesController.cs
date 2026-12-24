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
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public CategoriesController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var list = await _db.Categories
            .Where(c => c.HouseholdId == user.HouseholdId)
            .OrderBy(c => c.Type)
            .ThenBy(c => c.Name)
            .Select(c => new
            {
                c.Id,
                c.Name,
                type = c.Type.ToString(),
                typeId = (int)c.Type,
                c.Icon,
                c.Color,
                c.MonthlyLimit,
                c.IsDefault
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var category = new Category
        {
            HouseholdId = user.HouseholdId,
            Name = request.Name.Trim(),
            Type = request.Type,
            Icon = request.Icon,
            Color = request.Color,
            MonthlyLimit = request.MonthlyLimit,
            IsDefault = false
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            category.Id,
            category.Name,
            type = category.Type.ToString(),
            typeId = (int)category.Type,
            category.Icon,
            category.Color,
            category.MonthlyLimit,
            category.IsDefault
        });
    }

    [HttpPut("{id:int}/limit")]
    public async Task<IActionResult> UpdateLimit(int id, [FromBody] UpdateCategoryLimitRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var cat = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id && c.HouseholdId == user.HouseholdId);
        if (cat is null) return NotFound();

        cat.MonthlyLimit = request.MonthlyLimit is > 0 ? request.MonthlyLimit : null;
        await _db.SaveChangesAsync();
        return Ok(new { cat.Id, cat.MonthlyLimit });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var cat = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id && c.HouseholdId == user.HouseholdId);
        if (cat is null) return NotFound();

        var inUse = await _db.Transactions.AnyAsync(t => t.CategoryId == id)
                 || await _db.RecurringBills.AnyAsync(b => b.CategoryId == id);
        if (inUse)
            return BadRequest(new { message = "Bu kategoriye bağlı işlemler olduğu için silinemez." });

        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Kategori silindi." });
    }
}

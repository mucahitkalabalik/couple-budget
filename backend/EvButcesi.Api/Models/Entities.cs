using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EvButcesi.Api.Models;

public enum TransactionType
{
    Income = 1,     // Gelir
    Expense = 2,    // Harcama
    FixedCost = 3,  // Masraf (Sabit / Fatura)
    Savings = 4     // Birikim
}

public enum TransactionScope
{
    Shared = 1,     // Ortak (Ben + Eşim)
    Personal = 2    // Kişisel
}

public class Household
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = "Ev Bütçemiz";

    [MaxLength(16)]
    public string InviteCode { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal MonthlySpendingLimit { get; set; } = 35000m;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<ApplicationUser> Members { get; set; } = new List<ApplicationUser>();
    public ICollection<Category> Categories { get; set; } = new List<Category>();
    public ICollection<FinancialTransaction> Transactions { get; set; } = new List<FinancialTransaction>();
    public ICollection<SavingsGoal> SavingsGoals { get; set; } = new List<SavingsGoal>();
    public ICollection<RecurringBill> RecurringBills { get; set; } = new List<RecurringBill>();
}

public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(80)]
    public string DisplayName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string AvatarColor { get; set; } = "#0ea5e9";

    public int HouseholdId { get; set; }
    public Household? Household { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Category
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }
    public Household? Household { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    public TransactionType Type { get; set; }

    [MaxLength(40)]
    public string Icon { get; set; } = "Wallet";

    [MaxLength(20)]
    public string Color { get; set; } = "#6366f1";

    [Column(TypeName = "decimal(18,2)")]
    public decimal? MonthlyLimit { get; set; }

    public bool IsDefault { get; set; }
}

public class SavingsGoal
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }
    public Household? Household { get; set; }

    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TargetAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal CurrentAmount { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal Quantity { get; set; }

    [MaxLength(40)]
    public string AssetType { get; set; } = "TL"; // TL, Gram Altın, Çeyrek Altın, Yarım Altın, USD, EUR, Fon

    [MaxLength(20)]
    public string Color { get; set; } = "#10b981";

    public DateTime? TargetDate { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class FinancialTransaction
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }
    public Household? Household { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int? SavingsGoalId { get; set; }
    public SavingsGoal? SavingsGoal { get; set; }

    public TransactionType Type { get; set; }
    public TransactionScope Scope { get; set; } = TransactionScope.Shared;

    [Required, MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(400)]
    public string? Notes { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    public DateTime TransactionDate { get; set; } = DateTime.Today;

    [MaxLength(40)]
    public string PaymentMethod { get; set; } = "Kart"; // Nakit, Kart, Havale/EFT, Otomatik Ödeme

    public int InstallmentIndex { get; set; } = 1;
    public int InstallmentTotal { get; set; } = 1;

    [MaxLength(40)]
    public string? AssetType { get; set; }

    [Column(TypeName = "decimal(18,4)")]
    public decimal? AssetQuantity { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class RecurringBill
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }
    public Household? Household { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal ExpectedAmount { get; set; }

    [Range(1, 31)]
    public int DueDayOfMonth { get; set; } = 15;

    public bool IsActive { get; set; } = true;

    public int? LastPaidYear { get; set; }
    public int? LastPaidMonth { get; set; }
}

public class ShoppingItem
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }
    public Household? Household { get; set; }

    [Required]
    public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser? CreatedByUser { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Required, MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal EstimatedAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? ActualAmount { get; set; }

    [MaxLength(20)]
    public string Priority { get; set; } = "Orta"; // Düşük, Orta, Yüksek

    [MaxLength(300)]
    public string? Notes { get; set; }

    public bool IsPurchased { get; set; }
    public DateTime? PurchasedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class QuickTemplate
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }
    public Household? Household { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    public TransactionType Type { get; set; } = TransactionType.Expense;
    public TransactionScope Scope { get; set; } = TransactionScope.Shared;

    [MaxLength(40)]
    public string PaymentMethod { get; set; } = "Kart";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class RateAlert
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }
    public Household? Household { get; set; }

    [Required, MaxLength(20)]
    public string AssetCode { get; set; } = "GRAM"; // USD, EUR, GRAM, CEYREK, YARIM

    [Required, MaxLength(10)]
    public string Condition { get; set; } = "below"; // below | above

    [Column(TypeName = "decimal(18,2)")]
    public decimal TargetPrice { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

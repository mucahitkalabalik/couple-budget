using System.ComponentModel.DataAnnotations;

namespace EvButcesi.Api.Models;

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password,
    bool RememberMe = true
);

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required, MaxLength(80)] string DisplayName,
    string? InviteCode,
    string? HouseholdName,
    string AvatarColor = "#ec4899"
);

public record UpdateProfileRequest(
    [Required, MaxLength(80)] string DisplayName,
    [MaxLength(20)] string AvatarColor,
    [MaxLength(100)] string? HouseholdName,
    decimal? MonthlySpendingLimit
);

public record CreateTransactionRequest(
    [Required] TransactionType Type,
    TransactionScope Scope,
    [Required] int CategoryId,
    int? SavingsGoalId,
    [Required, MaxLength(160)] string Title,
    [MaxLength(400)] string? Notes,
    [Range(0.01, 100000000)] decimal Amount,
    DateTime TransactionDate,
    [MaxLength(40)] string PaymentMethod,
    int InstallmentCount = 1
);

public record CreateCategoryRequest(
    [Required, MaxLength(80)] string Name,
    [Required] TransactionType Type,
    [MaxLength(40)] string Icon = "Tag",
    [MaxLength(20)] string Color = "#6366f1",
    decimal? MonthlyLimit = null
);

public record UpdateCategoryLimitRequest(decimal? MonthlyLimit);

public record CreateSavingsGoalRequest(
    [Required, MaxLength(120)] string Title,
    [Range(1, 1000000000)] decimal TargetAmount,
    decimal CurrentAmount = 0,
    decimal Quantity = 0,
    [MaxLength(40)] string AssetType = "TL",
    [MaxLength(20)] string Color = "#10b981",
    DateTime? TargetDate = null
);

public record AddSavingsContributionRequest(
    [Range(0.01, 100000000)] decimal Amount,
    [MaxLength(40)] string? AssetType,
    decimal? Quantity,
    [MaxLength(160)] string? Note,
    DateTime? Date
);

public record UpdateSavingsContributionRequest(
    [Range(0.01, 100000000)] decimal Amount,
    [MaxLength(40)] string? AssetType,
    decimal? Quantity,
    [MaxLength(160)] string? Note,
    DateTime? Date
);

public record CreateRecurringBillRequest(
    [Required, MaxLength(120)] string Title,
    [Required] int CategoryId,
    [Range(0.01, 100000000)] decimal ExpectedAmount,
    [Range(1, 31)] int DueDayOfMonth
);

public record PayRecurringBillRequest(
    decimal? ActualAmount,
    DateTime? PaidDate,
    [MaxLength(40)] string PaymentMethod = "Otomatik Ödeme"
);

public record CreateShoppingItemRequest(
    [Required, MaxLength(160)] string Title,
    [Required] int CategoryId,
    [Range(0.01, 100000000)] decimal EstimatedAmount,
    [MaxLength(20)] string Priority = "Orta",
    [MaxLength(300)] string? Notes = null
);

public record PurchaseShoppingItemRequest(
    decimal? ActualAmount,
    [MaxLength(40)] string PaymentMethod = "Kart"
);

public record CreateQuickTemplateRequest(
    [Required, MaxLength(120)] string Title,
    [Required] int CategoryId,
    [Range(0.01, 100000000)] decimal Amount,
    TransactionType Type = TransactionType.Expense,
    TransactionScope Scope = TransactionScope.Shared,
    [MaxLength(40)] string PaymentMethod = "Kart"
);

public record CreateRateAlertRequest(
    [Required, MaxLength(20)] string AssetCode,
    [Required, MaxLength(10)] string Condition,
    [Range(0.01, 10000000)] decimal TargetPrice
);

public record AssistantChatTurnDto(string Role, string Text);

public record AssistantChatRequest(
    [Required] string Message,
    int? Year,
    int? Month,
    List<AssistantChatTurnDto>? History
);

using BudgetTracker.Entities.Enums;

namespace BudgetTracker.Entities.DTOs;

/// <summary>
/// Tüm API yanıtlarında kullanılan standart sonuç zarfı.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }

    public static ApiResponse<T> Ok(T data, string message = "") => new()
    {
        Success = true,
        Message = message,
        Data = data
    };

    public static ApiResponse<T> Fail(string message, Dictionary<string, string[]>? errors = null) => new()
    {
        Success = false,
        Message = message,
        Errors = errors
    };
}

// --- Auth DTOs ---
public class RegisterDto
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public UserProfileDto User { get; set; } = new();
    public int RecurringCreatedCount { get; set; }
    public List<BadgeDto> NewlyEarnedBadges { get; set; } = new();
}

public class UserProfileDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int StreakCount { get; set; }
    public DateOnly? LastEntryDate { get; set; }
}

// --- Transaction DTOs ---
public class TransactionCreateDto
{
    public TransactionType Type { get; set; }
    /// <summary>
    /// Türkçe veya noktalı tutar metni ("450,50", "1.000,01", "12.50") desteklenir.
    /// </summary>
    public string AmountText { get; set; } = string.Empty;
    public Category? Category { get; set; }
    public DateOnly? Date { get; set; }
    public string? Description { get; set; }
    public bool IsRecurring { get; set; }
}

public class TransactionUpdateDto
{
    public TransactionType Type { get; set; }
    public string AmountText { get; set; } = string.Empty;
    public Category? Category { get; set; }
    public DateOnly? Date { get; set; }
    public string? Description { get; set; }
    public bool IsRecurring { get; set; }
}

public class TransactionDto
{
    public string Id { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public string TypeName => Type.ToDisplayName();
    public long AmountKurus { get; set; }
    public decimal Amount => AmountKurus / 100m;
    public Category Category { get; set; }
    public string CategoryName => Category.ToDisplayName();
    public DateOnly Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsRecurring { get; set; }
}

public class TransactionFilterDto
{
    public Category? Category { get; set; }
    public TransactionType? Type { get; set; }
    /// <summary>
    /// "YYYY-MM" biçiminde ay filtresi (ör. "2026-11").
    /// </summary>
    public string? Month { get; set; }
}

public class TransactionActionResultDto
{
    public TransactionDto? Transaction { get; set; }
    public decimal AvailableBalance { get; set; }
    public List<AlertDto> Alerts { get; set; } = new();
    public List<BadgeDto> NewlyEarnedBadges { get; set; } = new();
}

// --- Limit & Alert DTOs ---
public class LimitUpsertDto
{
    public Category Category { get; set; }
    public string MonthlyLimitText { get; set; } = string.Empty;
}

public class BudgetLimitDto
{
    public string Id { get; set; } = string.Empty;
    public Category Category { get; set; }
    public string CategoryName => Category.ToDisplayName();
    public long MonthlyLimitKurus { get; set; }
    public decimal MonthlyLimit => MonthlyLimitKurus / 100m;
}

public class AlertDto
{
    public Category Category { get; set; }
    public string CategoryName => Category.ToDisplayName();
    public AlertLevel Level { get; set; }
    public decimal Ratio { get; set; }
    public decimal SpentAmount { get; set; }
    public decimal LimitAmount { get; set; }
    public decimal ExceededAmount { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class LimitOverviewRowDto
{
    public Category Category { get; set; }
    public string CategoryName => Category.ToDisplayName();
    public decimal? MonthlyLimit { get; set; }
    public decimal SpentThisMonth { get; set; }
    public decimal? UsageRatio { get; set; }
    public decimal? RemainingOrExceeded { get; set; }
    public AlertLevel? AlertLevel { get; set; }
    public string StatusText { get; set; } = "Limit yok";
}

// --- Goal DTOs ---
public class GoalCreateDto
{
    public string Name { get; set; } = string.Empty;
    public string TargetAmountText { get; set; } = string.Empty;
}

public class GoalAllocateDto
{
    public string AmountText { get; set; } = string.Empty;
}

public class SavingsGoalDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public long TargetAmountKurus { get; set; }
    public long SavedAmountKurus { get; set; }
    public decimal TargetAmount => TargetAmountKurus / 100m;
    public decimal SavedAmount => SavedAmountKurus / 100m;
    public decimal RemainingAmount => (TargetAmountKurus - SavedAmountKurus) / 100m;
    public int ProgressPercentage { get; set; }
    public GoalStatus Status { get; set; }
    public string StatusName => Status.ToDisplayName();
    public bool IsCompleted => Status == GoalStatus.TAMAMLANDI;
}

public class GoalActionResultDto
{
    public SavingsGoalDto Goal { get; set; } = new();
    public decimal AvailableBalance { get; set; }
    public List<BadgeDto> NewlyEarnedBadges { get; set; } = new();
}

// --- Report & Dashboard DTOs ---
public class MonthlySummaryDto
{
    public string Month { get; set; } = string.Empty;
    public decimal TotalIncome { get; set; }
    public decimal TotalExpense { get; set; }
    public decimal MonthlyRemaining { get; set; }
    public decimal AvailableBalance { get; set; }
    public decimal TotalGoalSaved { get; set; }
}

public class CategoryDistributionItemDto
{
    public Category Category { get; set; }
    public string CategoryName => Category.ToDisplayName();
    public decimal Amount { get; set; }
    public decimal Percentage { get; set; }
}

public class DailySpendSuggestionDto
{
    public bool Show { get; set; }
    public bool IsOverBudget { get; set; }
    public decimal DailyLimit { get; set; }
    public int RemainingDays { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class DashboardOverviewDto
{
    public MonthlySummaryDto Summary { get; set; } = new();
    public DailySpendSuggestionDto DailySuggestion { get; set; } = new();
    public List<AlertDto> Alerts { get; set; } = new();
    public List<LimitOverviewRowDto> Limits { get; set; } = new();
    public List<CategoryDistributionItemDto> CategoryDistribution { get; set; } = new();
    public List<TransactionDto> RecentTransactions { get; set; } = new();
    public List<SavingsGoalDto> Goals { get; set; } = new();
}

// --- Badge & Profile DTOs ---
public class BadgeDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsEarned { get; set; }
    public DateTime? EarnedAt { get; set; }
}

public class ProfileOverviewDto
{
    public UserProfileDto User { get; set; } = new();
    public List<BadgeDto> Badges { get; set; } = new();
    public int StreakTarget { get; set; } = 30;
}

// --- Backup DTOs (FR-14: Şifre özeti hariç) ---
public class BackupDataDto
{
    public string Version { get; set; } = "1.0";
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
    public int StreakCount { get; set; }
    public DateOnly? LastEntryDate { get; set; }
    public List<BackupTransactionDto> Transactions { get; set; } = new();
    public List<BackupLimitDto> Limits { get; set; } = new();
    public List<BackupGoalDto> Goals { get; set; } = new();
    public List<BackupBadgeDto> Badges { get; set; } = new();
}

public class BackupTransactionDto
{
    public string Id { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public long AmountKurus { get; set; }
    public Category Category { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsRecurring { get; set; }
    public string? RecurringSourceId { get; set; }
}

public class BackupLimitDto
{
    public Category Category { get; set; }
    public long MonthlyLimitKurus { get; set; }
}

public class BackupGoalDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public long TargetAmountKurus { get; set; }
    public long SavedAmountKurus { get; set; }
    public GoalStatus Status { get; set; }
}

public class BackupBadgeDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime EarnedAt { get; set; }
}

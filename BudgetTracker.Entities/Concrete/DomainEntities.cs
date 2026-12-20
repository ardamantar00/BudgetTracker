using BudgetTracker.Entities.Enums;

namespace BudgetTracker.Entities.Concrete;

/// <summary>
/// Uygulama kullanıcısını ve Düzenli Kayıtçı rozet sayacını tutar (FR-01, FR-12.3).
/// </summary>
public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int StreakCount { get; set; } = 0;
    public DateOnly? LastEntryDate { get; set; }

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<BudgetLimit> BudgetLimits { get; set; } = new List<BudgetLimit>();
    public ICollection<SavingsGoal> SavingsGoals { get; set; } = new List<SavingsGoal>();
    public ICollection<Badge> Badges { get; set; } = new List<Badge>();
}

/// <summary>
/// Tek bir gelir veya gider kaydını temsil eder (FR-03, FR-13).
/// Tutarlar NFR-03 gereği yuvarlama sapmasını önlemek için kuruş (long) cinsinden tutulur.
/// </summary>
public class Transaction
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserId { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public long AmountKurus { get; set; }
    public Category Category { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsRecurring { get; set; }
    /// <summary>
    /// Tekrarlayan bir işlemden otomatik üretildiyse kaynak işlem kimliği (FR-13).
    /// </summary>
    public string? RecurringSourceId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}

/// <summary>
/// Kategori bazında aylık gider limiti (FR-06, FR-07).
/// </summary>
public class BudgetLimit
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserId { get; set; } = string.Empty;
    public Category Category { get; set; }
    public long MonthlyLimitKurus { get; set; }

    public User? User { get; set; }
}

/// <summary>
/// Kullanıcının tasarruf hedefi (FR-10, FR-11).
/// </summary>
public class SavingsGoal
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public long TargetAmountKurus { get; set; }
    public long SavedAmountKurus { get; set; }
    public GoalStatus Status { get; set; } = GoalStatus.AKTIF;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }

    /// <summary>
    /// İlerleme yüzdesini aşağı yuvarlayarak hesaplar (FR-11.1: 24.999,99 / 25.000,00 -> %99).
    /// </summary>
    public int GetProgressPercentage()
    {
        if (TargetAmountKurus <= 0) return 0;
        if (SavedAmountKurus >= TargetAmountKurus) return 100;
        return (int)Math.Floor((decimal)SavedAmountKurus * 100m / TargetAmountKurus);
    }
}

/// <summary>
/// Kullanıcının kazandığı rozet kaydı (FR-12).
/// </summary>
public class Badge
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime EarnedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}

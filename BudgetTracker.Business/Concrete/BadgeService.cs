using AutoMapper;
using BudgetTracker.Business.Abstract;
using BudgetTracker.Business.Helpers;
using BudgetTracker.DataAccess.Abstract;
using BudgetTracker.Entities.Concrete;
using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;

namespace BudgetTracker.Business.Concrete;

/// <summary>
/// Üç rozet koşulunu kontrol eder ve her rozetin yalnızca bir kez verilmesini sağlar (FR-12).
/// </summary>
public class BadgeService : IBadgeService
{
    public const string CodeDisciplinedBudgeter = "DISIPLINLI_BUTCECI";
    public const string CodeGoalHunter = "HEDEF_AVCISI";
    public const string CodeRegularRecorder = "DUZENLI_KAYITCI";

    private static readonly (string Code, string Name, string Description)[] AllBadgeDefinitions =
    {
        (CodeDisciplinedBudgeter, "Disiplinli Bütçeci", "Ay bittiğinde tanımlı tüm kategori limitlerinin içinde kal."),
        (CodeGoalHunter, "Hedef Avcısı", "İlk tasarruf hedefini %100 tamamla."),
        (CodeRegularRecorder, "Düzenli Kayıtçı", "30 gün üst üste her gün en az bir işlem kaydet.")
    };

    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IDateTimeProvider _clock;

    public BadgeService(IUnitOfWork uow, IMapper mapper, IDateTimeProvider clock)
    {
        _uow = uow;
        _mapper = mapper;
        _clock = clock;
    }

    /// <summary>
    /// FR-12.1: Ay bittiğinde en az 1 limit tanımlıysa ve hiçbiri aşılmadıysa verilir (eşitlik aşım sayılmaz).
    /// </summary>
    public async Task<BadgeDto?> CheckDisciplinedBudgeterAsync(string userId, string completedMonth)
    {
        if (await HasBadgeAsync(userId, CodeDisciplinedBudgeter))
            return null;

        if (!MoneyParser.TryParseYearMonth(completedMonth, out int year, out int month))
            return null;

        // Sadece tamamlanmış (geçmiş) aylar için verilir
        var today = _clock.Today;
        var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        if (monthEnd >= today)
            return null;

        var limits = await _uow.BudgetLimits.GetAllAsync(l => l.UserId == userId);
        if (limits.Count == 0)
            return null;

        var monthStart = new DateOnly(year, month, 1);
        var expenses = await _uow.Transactions.GetAllAsync(t =>
            t.UserId == userId &&
            t.Type == TransactionType.GIDER &&
            t.Date >= monthStart &&
            t.Date <= monthEnd);

        var spentByCategory = expenses
            .GroupBy(t => t.Category)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.AmountKurus));

        foreach (var limit in limits)
        {
            long spent = spentByCategory.GetValueOrDefault(limit.Category, 0);
            if (spent > limit.MonthlyLimitKurus)
                return null;
        }

        return await AwardBadgeAsync(userId, CodeDisciplinedBudgeter);
    }

    /// <summary>
    /// FR-12.2: İlk tasarruf hedefi tamamlanınca verilir.
    /// </summary>
    public async Task<BadgeDto?> CheckGoalHunterAsync(string userId)
    {
        if (await HasBadgeAsync(userId, CodeGoalHunter))
            return null;

        bool hasCompletedGoal = await _uow.SavingsGoals.AnyAsync(g =>
            g.UserId == userId && g.Status == GoalStatus.TAMAMLANDI);

        if (!hasCompletedGoal)
            return null;

        return await AwardBadgeAsync(userId, CodeGoalHunter);
    }

    /// <summary>
    /// FR-12.3: 30 gün üst üste her gün en az bir işlem girilince verilir; 1 gün atlanırsa seri 1'e düşer.
    /// </summary>
    public async Task<BadgeDto?> UpdateStreakAndCheckRegularRecorderAsync(string userId, DateOnly entryDate)
    {
        var user = await _uow.Users.GetByIdAsync(userId);
        if (user is null) return null;

        if (!user.LastEntryDate.HasValue)
        {
            user.StreakCount = 1;
            user.LastEntryDate = entryDate;
        }
        else if (entryDate == user.LastEntryDate.Value)
        {
            // Aynı gün içinde yeni işlem: seri korunur
        }
        else if (entryDate == user.LastEntryDate.Value.AddDays(1))
        {
            user.StreakCount += 1;
            user.LastEntryDate = entryDate;
        }
        else if (entryDate > user.LastEntryDate.Value.AddDays(1))
        {
            // En az 1 gün atlandı: seri 1'e sıfırlanır (Test 62)
            user.StreakCount = 1;
            user.LastEntryDate = entryDate;
        }
        // Geçmiş tarihli bir işlem son kayıt tarihinden eskiyse seriyi bozmaz

        _uow.Users.Update(user);
        await _uow.SaveChangesAsync();

        if (user.StreakCount >= 30 && !await HasBadgeAsync(userId, CodeRegularRecorder))
        {
            return await AwardBadgeAsync(userId, CodeRegularRecorder);
        }

        return null;
    }

    /// <summary>
    /// Tüm rozet tanımlarını kullanıcının kazanma durumuyla birlikte döner (FR-12.4).
    /// </summary>
    public async Task<List<BadgeDto>> GetAllBadgesWithStatusAsync(string userId)
    {
        var earned = await _uow.Badges.GetAllAsync(b => b.UserId == userId);
        var earnedMap = earned.ToDictionary(b => b.Code, b => b);

        return AllBadgeDefinitions.Select(def =>
        {
            if (earnedMap.TryGetValue(def.Code, out var b))
            {
                return new BadgeDto
                {
                    Code = def.Code,
                    Name = def.Name,
                    Description = def.Description,
                    IsEarned = true,
                    EarnedAt = b.EarnedAt
                };
            }

            return new BadgeDto
            {
                Code = def.Code,
                Name = def.Name,
                Description = def.Description,
                IsEarned = false,
                EarnedAt = null
            };
        }).ToList();
    }

    private Task<bool> HasBadgeAsync(string userId, string code)
        => _uow.Badges.AnyAsync(b => b.UserId == userId && b.Code == code);

    private async Task<BadgeDto> AwardBadgeAsync(string userId, string code)
    {
        var def = AllBadgeDefinitions.First(d => d.Code == code);
        var badge = new Badge
        {
            UserId = userId,
            Code = def.Code,
            Name = def.Name,
            Description = def.Description,
            EarnedAt = _clock.UtcNow
        };
        await _uow.Badges.AddAsync(badge);
        await _uow.SaveChangesAsync();
        return _mapper.Map<BadgeDto>(badge);
    }
}

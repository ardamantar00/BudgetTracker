using AutoMapper;
using BudgetTracker.Business.Abstract;
using BudgetTracker.Business.Helpers;
using BudgetTracker.DataAccess.Abstract;
using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;

namespace BudgetTracker.Business.Concrete;

/// <summary>
/// Kullanılabilir bakiye, aylık özet, kategori dağılımı ve günlük harcama sınırı hesaplar (FR-08, FR-09, FR-15).
/// </summary>
public class ReportService : IReportService
{
    private readonly IUnitOfWork _uow;
    private readonly ILimitManager _limitManager;
    private readonly IMapper _mapper;
    private readonly IDateTimeProvider _clock;

    public ReportService(IUnitOfWork uow, ILimitManager limitManager, IMapper mapper, IDateTimeProvider clock)
    {
        _uow = uow;
        _limitManager = limitManager;
        _mapper = mapper;
        _clock = clock;
    }

    /// <summary>
    /// Kullanılabilir Bakiye = Toplam Gelir - Toplam Gider - Hedeflerde Biriken Tutar (kuruş).
    /// </summary>
    public async Task<long> GetAvailableBalanceKurusAsync(string userId)
    {
        var txs = await _uow.Transactions.GetAllAsync(t => t.UserId == userId);
        long totalIncome = txs.Where(t => t.Type == TransactionType.GELIR).Sum(t => t.AmountKurus);
        long totalExpense = txs.Where(t => t.Type == TransactionType.GIDER).Sum(t => t.AmountKurus);

        var goals = await _uow.SavingsGoals.GetAllAsync(g => g.UserId == userId);
        long totalGoalSaved = goals.Sum(g => g.SavedAmountKurus);

        return totalIncome - totalExpense - totalGoalSaved;
    }

    public async Task<decimal> GetAvailableBalanceAsync(string userId)
        => (await GetAvailableBalanceKurusAsync(userId)) / 100m;

    /// <summary>
    /// Seçilen ayın Toplam Gelir, Toplam Gider, Aylık Kalan ve genel Kullanılabilir Bakiye özeti (FR-08).
    /// </summary>
    public async Task<MonthlySummaryDto> GetMonthlySummaryAsync(string userId, string month)
    {
        if (!MoneyParser.TryParseYearMonth(month, out int year, out int monthNum))
        {
            var today = _clock.Today;
            year = today.Year;
            monthNum = today.Month;
            month = MoneyParser.ToYearMonth(today);
        }

        var start = new DateOnly(year, monthNum, 1);
        var end = new DateOnly(year, monthNum, DateTime.DaysInMonth(year, monthNum));

        var allTxs = await _uow.Transactions.GetAllAsync(t => t.UserId == userId);
        var monthTxs = allTxs.Where(t => t.Date >= start && t.Date <= end).ToList();

        long monthIncome = monthTxs.Where(t => t.Type == TransactionType.GELIR).Sum(t => t.AmountKurus);
        long monthExpense = monthTxs.Where(t => t.Type == TransactionType.GIDER).Sum(t => t.AmountKurus);
        long monthRemaining = monthIncome - monthExpense;

        long totalIncome = allTxs.Where(t => t.Type == TransactionType.GELIR).Sum(t => t.AmountKurus);
        long totalExpense = allTxs.Where(t => t.Type == TransactionType.GIDER).Sum(t => t.AmountKurus);

        var goals = await _uow.SavingsGoals.GetAllAsync(g => g.UserId == userId);
        long totalGoalSaved = goals.Sum(g => g.SavedAmountKurus);

        return new MonthlySummaryDto
        {
            Month = month,
            TotalIncome = monthIncome / 100m,
            TotalExpense = monthExpense / 100m,
            MonthlyRemaining = monthRemaining / 100m,
            AvailableBalance = (totalIncome - totalExpense - totalGoalSaved) / 100m,
            TotalGoalSaved = totalGoalSaved / 100m
        };
    }

    /// <summary>
    /// FR-09: Aylık giderlerin kategori dağılımı; yüzdelerin toplamı her zaman tam %100,00 olur (Test 34).
    /// </summary>
    public async Task<List<CategoryDistributionItemDto>> GetCategoryDistributionAsync(string userId, string month)
    {
        if (!MoneyParser.TryParseYearMonth(month, out int year, out int monthNum))
            return new List<CategoryDistributionItemDto>();

        var start = new DateOnly(year, monthNum, 1);
        var end = new DateOnly(year, monthNum, DateTime.DaysInMonth(year, monthNum));

        var expenses = await _uow.Transactions.GetAllAsync(t =>
            t.UserId == userId &&
            t.Type == TransactionType.GIDER &&
            t.Date >= start &&
            t.Date <= end);

        long totalExpense = expenses.Sum(t => t.AmountKurus);
        if (totalExpense <= 0)
            return new List<CategoryDistributionItemDto>();

        var grouped = expenses
            .GroupBy(t => t.Category)
            .Select(g => new { Category = g.Key, AmountKurus = g.Sum(t => t.AmountKurus) })
            .OrderByDescending(x => x.AmountKurus)
            .ThenBy(x => x.Category)
            .ToList();

        // Largest Remainder Method ile 10000 baz puan (%100,00) tam toplam garantisi
        var raw = grouped.Select((item, idx) =>
        {
            decimal exactBps = (decimal)item.AmountKurus * 10000m / totalExpense;
            int floorBps = (int)Math.Floor(exactBps);
            decimal remainder = exactBps - floorBps;
            return (Index: idx, item.Category, item.AmountKurus, FloorBps: floorBps, Remainder: remainder);
        }).ToList();

        int remainingBps = 10000 - raw.Sum(x => x.FloorBps);
        var bonusIndices = raw
            .OrderByDescending(x => x.Remainder)
            .ThenBy(x => x.Index)
            .Take(remainingBps)
            .Select(x => x.Index)
            .ToHashSet();

        return raw.Select(x => new CategoryDistributionItemDto
        {
            Category = x.Category,
            Amount = x.AmountKurus / 100m,
            Percentage = (x.FloorBps + (bonusIndices.Contains(x.Index) ? 1 : 0)) / 100m
        }).ToList();
    }

    /// <summary>
    /// FR-15: Günlük Harcama Sınırı = ayın Kalan Bakiyesi ÷ ayın kalan gün sayısı (bugün dahil), 2 ondalığa aşağı yuvarlanır.
    /// Yalnızca içinde bulunulan ay için gösterilir.
    /// </summary>
    public async Task<DailySpendSuggestionDto> GetDailySpendSuggestionAsync(string userId, string month)
    {
        var today = _clock.Today;
        var currentMonth = MoneyParser.ToYearMonth(today);

        if (!string.Equals(month, currentMonth, StringComparison.Ordinal))
        {
            return new DailySpendSuggestionDto { Show = false };
        }

        var summary = await GetMonthlySummaryAsync(userId, month);
        int daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
        int remainingDays = daysInMonth - today.Day + 1; // bugün dahil

        if (summary.MonthlyRemaining <= 0m)
        {
            return new DailySpendSuggestionDto
            {
                Show = true,
                IsOverBudget = true,
                DailyLimit = 0m,
                RemainingDays = remainingDays,
                Message = "Bu ay bütçeni aştın"
            };
        }

        long remainingKurus = (long)Math.Round(summary.MonthlyRemaining * 100m);
        long dailyKurus = remainingKurus / remainingDays; // tamsayı bölme = 2 ondalığa aşağı yuvarlama
        decimal dailyTl = dailyKurus / 100m;

        return new DailySpendSuggestionDto
        {
            Show = true,
            IsOverBudget = false,
            DailyLimit = dailyTl,
            RemainingDays = remainingDays,
            Message = $"Ay sonuna kadar ({remainingDays} gün) günde en fazla {MoneyParser.FormatTl(dailyTl)} harcayabilirsin."
        };
    }

    /// <summary>
    /// Özet (Ana Sayfa) ekranı için tüm bileşenleri tek çağrıda döner (Bölüm 8.2.2).
    /// </summary>
    public async Task<DashboardOverviewDto> GetDashboardOverviewAsync(string userId, string? month = null)
    {
        var targetMonth = MoneyParser.TryParseYearMonth(month, out _, out _)
            ? month!
            : MoneyParser.ToYearMonth(_clock.Today);

        var summary = await GetMonthlySummaryAsync(userId, targetMonth);
        var daily = await GetDailySpendSuggestionAsync(userId, targetMonth);
        var alerts = await _limitManager.CheckLimitsAsync(userId, targetMonth);
        var limits = await _limitManager.GetLimitOverviewAsync(userId, targetMonth);
        var distribution = await GetCategoryDistributionAsync(userId, targetMonth);

        var allTxs = await _uow.Transactions.GetAllAsync(t => t.UserId == userId);
        var recent = allTxs
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAt)
            .Take(6)
            .Select(t => _mapper.Map<TransactionDto>(t))
            .ToList();

        var goals = (await _uow.SavingsGoals.GetAllAsync(g => g.UserId == userId))
            .OrderBy(g => g.Status)
            .ThenByDescending(g => g.CreatedAt)
            .Select(g => _mapper.Map<SavingsGoalDto>(g))
            .ToList();

        return new DashboardOverviewDto
        {
            Summary = summary,
            DailySuggestion = daily,
            Alerts = alerts,
            Limits = limits.Where(l => l.MonthlyLimit.HasValue).ToList(),
            CategoryDistribution = distribution,
            RecentTransactions = recent,
            Goals = goals
        };
    }
}

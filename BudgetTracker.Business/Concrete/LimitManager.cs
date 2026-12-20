using AutoMapper;
using BudgetTracker.Business.Abstract;
using BudgetTracker.Business.Helpers;
using BudgetTracker.DataAccess.Abstract;
using BudgetTracker.Entities.Concrete;
using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;
using FluentValidation;

namespace BudgetTracker.Business.Concrete;

/// <summary>
/// Kategori limitlerini yönetir ve %80 sarı / >%100 kırmızı uyarılarını üretir (FR-06, FR-07).
/// </summary>
public class LimitManager : ILimitManager
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IValidator<LimitUpsertDto> _validator;

    public LimitManager(IUnitOfWork uow, IMapper mapper, IValidator<LimitUpsertDto> validator)
    {
        _uow = uow;
        _mapper = mapper;
        _validator = validator;
    }

    public async Task<BudgetLimitDto> SetLimitAsync(string userId, LimitUpsertDto dto)
    {
        var validation = await _validator.ValidateAsync(dto);
        if (!validation.IsValid)
            throw BusinessException.FromValidation(validation);

        MoneyParser.TryParseToKurus(dto.MonthlyLimitText, out long kurus, out _);

        var existing = await _uow.BudgetLimits.FirstOrDefaultAsync(l =>
            l.UserId == userId && l.Category == dto.Category);

        if (existing is not null)
        {
            existing.MonthlyLimitKurus = kurus;
            _uow.BudgetLimits.Update(existing);
            await _uow.SaveChangesAsync();
            return _mapper.Map<BudgetLimitDto>(existing);
        }

        var limit = new BudgetLimit
        {
            UserId = userId,
            Category = dto.Category,
            MonthlyLimitKurus = kurus
        };

        await _uow.BudgetLimits.AddAsync(limit);
        await _uow.SaveChangesAsync();
        return _mapper.Map<BudgetLimitDto>(limit);
    }

    public async Task DeleteLimitAsync(string userId, Category category)
    {
        var existing = await _uow.BudgetLimits.FirstOrDefaultAsync(l =>
            l.UserId == userId && l.Category == category);

        if (existing is not null)
        {
            _uow.BudgetLimits.Remove(existing);
            await _uow.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Belirtilen ay ("YYYY-MM") için limiti olan kategorilerin kullanım oranını hesaplar ve Alert üretir (FR-07).
    /// </summary>
    public async Task<List<AlertDto>> CheckLimitsAsync(string userId, string month)
    {
        if (!MoneyParser.TryParseYearMonth(month, out int year, out int monthNum))
            return new List<AlertDto>();

        var limits = await _uow.BudgetLimits.GetAllAsync(l => l.UserId == userId);
        if (limits.Count == 0)
            return new List<AlertDto>();

        var start = new DateOnly(year, monthNum, 1);
        var end = new DateOnly(year, monthNum, DateTime.DaysInMonth(year, monthNum));

        var expenses = await _uow.Transactions.GetAllAsync(t =>
            t.UserId == userId &&
            t.Type == TransactionType.GIDER &&
            t.Date >= start &&
            t.Date <= end);

        var spentMap = expenses
            .GroupBy(t => t.Category)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.AmountKurus));

        var alerts = new List<AlertDto>();

        foreach (var limit in limits)
        {
            long spent = spentMap.GetValueOrDefault(limit.Category, 0);
            if (limit.MonthlyLimitKurus <= 0) continue;

            decimal ratio = (decimal)spent * 100m / limit.MonthlyLimitKurus;

            if (spent > limit.MonthlyLimitKurus)
            {
                long exceeded = spent - limit.MonthlyLimitKurus;
                alerts.Add(new AlertDto
                {
                    Category = limit.Category,
                    Level = AlertLevel.KIRMIZI,
                    Ratio = Math.Round(ratio, 2),
                    SpentAmount = spent / 100m,
                    LimitAmount = limit.MonthlyLimitKurus / 100m,
                    ExceededAmount = exceeded / 100m,
                    Message = $"{limit.Category.ToDisplayName()} limiti {MoneyParser.FormatTl(exceeded)} aşıldı"
                });
            }
            else if (ratio >= 80m)
            {
                int roundedPercent = (int)Math.Floor(ratio);
                alerts.Add(new AlertDto
                {
                    Category = limit.Category,
                    Level = AlertLevel.SARI,
                    Ratio = Math.Round(ratio, 2),
                    SpentAmount = spent / 100m,
                    LimitAmount = limit.MonthlyLimitKurus / 100m,
                    ExceededAmount = 0m,
                    Message = $"{limit.Category.ToDisplayName()} limitinin %{roundedPercent}'ine ulaştın"
                });
            }
        }

        // Kırmızı uyarılar üstte, sonra en yüksek oranlılar
        return alerts
            .OrderByDescending(a => a.Level == AlertLevel.KIRMIZI)
            .ThenByDescending(a => a.Ratio)
            .ToList();
    }

    /// <summary>
    /// Limitler ekranı tablosu için tüm gider kategorilerinin mevcut ay durumunu döner (Bölüm 8.2.5).
    /// </summary>
    public async Task<List<LimitOverviewRowDto>> GetLimitOverviewAsync(string userId, string month)
    {
        if (!MoneyParser.TryParseYearMonth(month, out int year, out int monthNum))
            return new List<LimitOverviewRowDto>();

        var limits = await _uow.BudgetLimits.GetAllAsync(l => l.UserId == userId);
        var limitMap = limits.ToDictionary(l => l.Category, l => l.MonthlyLimitKurus);

        var start = new DateOnly(year, monthNum, 1);
        var end = new DateOnly(year, monthNum, DateTime.DaysInMonth(year, monthNum));

        var expenses = await _uow.Transactions.GetAllAsync(t =>
            t.UserId == userId &&
            t.Type == TransactionType.GIDER &&
            t.Date >= start &&
            t.Date <= end);

        var spentMap = expenses
            .GroupBy(t => t.Category)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.AmountKurus));

        var expenseCategories = Enum.GetValues<Category>()
            .Where(c => c != Category.BURS_MAAS)
            .ToList();

        var rows = new List<LimitOverviewRowDto>();
        foreach (var cat in expenseCategories)
        {
            long spent = spentMap.GetValueOrDefault(cat, 0);
            if (limitMap.TryGetValue(cat, out long limitKurus))
            {
                decimal ratio = (decimal)spent * 100m / limitKurus;
                AlertLevel? level = spent > limitKurus
                    ? AlertLevel.KIRMIZI
                    : (ratio >= 80m ? AlertLevel.SARI : null);

                string statusText = level switch
                {
                    AlertLevel.KIRMIZI => $"{MoneyParser.FormatTl(spent - limitKurus)} aşıldı",
                    AlertLevel.SARI => $"%{(int)Math.Floor(ratio)} kullanımda",
                    _ => "Normal"
                };

                rows.Add(new LimitOverviewRowDto
                {
                    Category = cat,
                    MonthlyLimit = limitKurus / 100m,
                    SpentThisMonth = spent / 100m,
                    UsageRatio = Math.Round(ratio, 2),
                    RemainingOrExceeded = (limitKurus - spent) / 100m,
                    AlertLevel = level,
                    StatusText = statusText
                });
            }
            else
            {
                rows.Add(new LimitOverviewRowDto
                {
                    Category = cat,
                    MonthlyLimit = null,
                    SpentThisMonth = spent / 100m,
                    UsageRatio = null,
                    RemainingOrExceeded = null,
                    AlertLevel = null,
                    StatusText = "Limit yok"
                });
            }
        }

        // Önce aşanlar ve yaklaşanlar, sonra limiti olanlar, en sonda limiti olmayanlar
        return rows
            .OrderByDescending(r => r.AlertLevel == AlertLevel.KIRMIZI)
            .ThenByDescending(r => r.AlertLevel == AlertLevel.SARI)
            .ThenByDescending(r => r.MonthlyLimit.HasValue)
            .ThenBy(r => r.Category)
            .ToList();
    }
}

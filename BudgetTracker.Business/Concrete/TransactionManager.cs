using AutoMapper;
using BudgetTracker.Business.Abstract;
using BudgetTracker.Business.Helpers;
using BudgetTracker.DataAccess.Abstract;
using BudgetTracker.Entities.Concrete;
using BudgetTracker.Entities.DTOs;
using FluentValidation;

namespace BudgetTracker.Business.Concrete;

/// <summary>
/// Gelir/gider ekleme, düzenleme, silme, filtreleme ve tekrarlayan işlem kopyalarını yönetir (FR-03 – FR-05, FR-13).
/// </summary>
public class TransactionManager : ITransactionManager
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IValidator<TransactionCreateDto> _createValidator;
    private readonly IValidator<TransactionUpdateDto> _updateValidator;
    private readonly ILimitManager _limitManager;
    private readonly IBadgeService _badgeService;
    private readonly IReportService _reportService;
    private readonly IDateTimeProvider _clock;

    public TransactionManager(
        IUnitOfWork uow,
        IMapper mapper,
        IValidator<TransactionCreateDto> createValidator,
        IValidator<TransactionUpdateDto> updateValidator,
        ILimitManager limitManager,
        IBadgeService badgeService,
        IReportService reportService,
        IDateTimeProvider clock)
    {
        _uow = uow;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _limitManager = limitManager;
        _badgeService = badgeService;
        _reportService = reportService;
        _clock = clock;
    }

    public async Task<TransactionActionResultDto> AddTransactionAsync(string userId, TransactionCreateDto dto)
    {
        var validation = await _createValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            throw BusinessException.FromValidation(validation);

        MoneyParser.TryParseToKurus(dto.AmountText, out long kurus, out _);

        var tx = new Transaction
        {
            UserId = userId,
            Type = dto.Type,
            AmountKurus = kurus,
            Category = dto.Category!.Value,
            Date = dto.Date!.Value,
            Description = (dto.Description ?? string.Empty).Trim(),
            IsRecurring = dto.IsRecurring,
            CreatedAt = _clock.UtcNow
        };

        await _uow.Transactions.AddAsync(tx);
        await _uow.SaveChangesAsync();

        var newlyEarned = new List<BadgeDto>();
        var streakBadge = await _badgeService.UpdateStreakAndCheckRegularRecorderAsync(userId, tx.Date);
        if (streakBadge is not null)
            newlyEarned.Add(streakBadge);

        string month = MoneyParser.ToYearMonth(tx.Date);
        var alerts = await _limitManager.CheckLimitsAsync(userId, month);
        var balance = await _reportService.GetAvailableBalanceAsync(userId);

        return new TransactionActionResultDto
        {
            Transaction = _mapper.Map<TransactionDto>(tx),
            AvailableBalance = balance,
            Alerts = alerts,
            NewlyEarnedBadges = newlyEarned
        };
    }

    public async Task<TransactionActionResultDto> UpdateTransactionAsync(string userId, string transactionId, TransactionUpdateDto dto)
    {
        var validation = await _updateValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            throw BusinessException.FromValidation(validation);

        var tx = await _uow.Transactions.FirstOrDefaultAsync(t => t.Id == transactionId && t.UserId == userId);
        if (tx is null)
            throw new BusinessException("İşlem bulunamadı", 404);

        MoneyParser.TryParseToKurus(dto.AmountText, out long kurus, out _);

        tx.Type = dto.Type;
        tx.AmountKurus = kurus;
        tx.Category = dto.Category!.Value;
        tx.Date = dto.Date!.Value;
        tx.Description = (dto.Description ?? string.Empty).Trim();
        // FR-13.2: Tekrar kapatılırsa yeni kopya oluşmaz, daha önce oluşmuş kopyalar silinmez
        tx.IsRecurring = dto.IsRecurring;

        _uow.Transactions.Update(tx);
        await _uow.SaveChangesAsync();

        string month = MoneyParser.ToYearMonth(tx.Date);
        var alerts = await _limitManager.CheckLimitsAsync(userId, month);
        var balance = await _reportService.GetAvailableBalanceAsync(userId);

        return new TransactionActionResultDto
        {
            Transaction = _mapper.Map<TransactionDto>(tx),
            AvailableBalance = balance,
            Alerts = alerts
        };
    }

    public async Task<TransactionActionResultDto> DeleteTransactionAsync(string userId, string transactionId)
    {
        var tx = await _uow.Transactions.FirstOrDefaultAsync(t => t.Id == transactionId && t.UserId == userId);
        if (tx is null)
            throw new BusinessException("İşlem bulunamadı", 404);

        string month = MoneyParser.ToYearMonth(tx.Date);
        _uow.Transactions.Remove(tx);
        await _uow.SaveChangesAsync();

        var alerts = await _limitManager.CheckLimitsAsync(userId, month);
        var balance = await _reportService.GetAvailableBalanceAsync(userId);

        return new TransactionActionResultDto
        {
            AvailableBalance = balance,
            Alerts = alerts
        };
    }

    public async Task<List<TransactionDto>> ListTransactionsAsync(string userId, TransactionFilterDto? filter = null)
    {
        var list = await _uow.Transactions.GetAllAsync(t => t.UserId == userId);

        if (filter is not null)
        {
            if (filter.Category.HasValue)
                list = list.Where(t => t.Category == filter.Category.Value).ToList();

            if (filter.Type.HasValue)
                list = list.Where(t => t.Type == filter.Type.Value).ToList();

            if (MoneyParser.TryParseYearMonth(filter.Month, out int year, out int monthNum))
            {
                var start = new DateOnly(year, monthNum, 1);
                var end = new DateOnly(year, monthNum, DateTime.DaysInMonth(year, monthNum));
                list = list.Where(t => t.Date >= start && t.Date <= end).ToList();
            }
        }

        // FR-05.1: Yeniden eskiye sıralı
        return list
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.CreatedAt)
            .Select(t => _mapper.Map<TransactionDto>(t))
            .ToList();
    }

    public async Task<TransactionDto?> GetByIdAsync(string userId, string transactionId)
    {
        var tx = await _uow.Transactions.FirstOrDefaultAsync(t => t.Id == transactionId && t.UserId == userId);
        return tx is null ? null : _mapper.Map<TransactionDto>(tx);
    }

    /// <summary>
    /// FR-13: Giriş yapıldığında, tekrarlayan işlemlerin içinde bulunulan aya ait kopyası yoksa
    /// ayın aynı gününde (ay kısaysa son gününde) yalnızca bir kopya oluşturur.
    /// </summary>
    public async Task<int> CreateRecurringForMonthAsync(string userId, DateOnly? referenceDate = null)
    {
        var today = referenceDate ?? _clock.Today;
        int targetYear = today.Year;
        int targetMonth = today.Month;
        int daysInTargetMonth = DateTime.DaysInMonth(targetYear, targetMonth);

        var allUserTxs = await _uow.Transactions.GetAllAsync(t => t.UserId == userId);

        // Tekrarlayan kaynak işlemler (orijinal kayıtlar: RecurringSourceId == null && IsRecurring == true)
        var recurringSources = allUserTxs
            .Where(t => t.IsRecurring && string.IsNullOrEmpty(t.RecurringSourceId))
            .ToList();

        int createdCount = 0;

        foreach (var source in recurringSources)
        {
            // Kaynak işlem zaten hedef ayda veya gelecek ayda oluşturulmuşsa kopya üretme
            if (source.Date.Year > targetYear || (source.Date.Year == targetYear && source.Date.Month >= targetMonth))
                continue;

            int targetDay = Math.Min(source.Date.Day, daysInTargetMonth);
            var targetDate = new DateOnly(targetYear, targetMonth, targetDay);

            // Gelecek tarihli kopya üretme (henüz o gün gelmediyse yine de ay içinde girişte üretilsin mi?
            // FR-13.1: "Kullanıcı giriş yaptığında, tekrarlayan işlemin içinde bulunulan aya ait kopyası yoksa ayın aynı gününde otomatik oluşturulur")
            // Test 44: 05.10.2026 kaynak, bugün 15.11.2026 -> 05.11.2026 kopya oluşur.
            // Test 45: 31.10.2026 kaynak, bugün 30.11.2026 -> 30.11.2026 kopya oluşur.
            if (targetDate > today)
                continue;

            bool alreadyExistsInTargetMonth = allUserTxs.Any(t =>
                t.RecurringSourceId == source.Id &&
                t.Date.Year == targetYear &&
                t.Date.Month == targetMonth);

            if (alreadyExistsInTargetMonth)
                continue;

            var copy = new Transaction
            {
                UserId = userId,
                Type = source.Type,
                AmountKurus = source.AmountKurus,
                Category = source.Category,
                Date = targetDate,
                Description = source.Description,
                IsRecurring = false,
                RecurringSourceId = source.Id,
                CreatedAt = _clock.UtcNow
            };

            await _uow.Transactions.AddAsync(copy);
            allUserTxs.Add(copy);
            createdCount++;
        }

        if (createdCount > 0)
            await _uow.SaveChangesAsync();

        return createdCount;
    }
}

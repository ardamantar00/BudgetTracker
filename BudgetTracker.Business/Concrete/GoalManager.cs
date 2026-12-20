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
/// Tasarruf hedeflerini oluşturma, para ayırma ve tamamlama süreçlerini yönetir (FR-10, FR-11).
/// </summary>
public class GoalManager : IGoalManager
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IValidator<GoalCreateDto> _createValidator;
    private readonly IValidator<GoalAllocateDto> _allocateValidator;
    private readonly IReportService _reportService;
    private readonly IBadgeService _badgeService;
    private readonly IDateTimeProvider _clock;

    public GoalManager(
        IUnitOfWork uow,
        IMapper mapper,
        IValidator<GoalCreateDto> createValidator,
        IValidator<GoalAllocateDto> allocateValidator,
        IReportService reportService,
        IBadgeService badgeService,
        IDateTimeProvider clock)
    {
        _uow = uow;
        _mapper = mapper;
        _createValidator = createValidator;
        _allocateValidator = allocateValidator;
        _reportService = reportService;
        _badgeService = badgeService;
        _clock = clock;
    }

    public async Task<SavingsGoalDto> CreateGoalAsync(string userId, GoalCreateDto dto)
    {
        var validation = await _createValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            throw BusinessException.FromValidation(validation);

        var trimmedName = dto.Name.Trim();

        // FR-10.1: Aynı isimde iki aktif hedef açılamaz (büyük/küçük harf duyarsız)
        var userGoals = await _uow.SavingsGoals.GetAllAsync(g =>
            g.UserId == userId && g.Status == GoalStatus.AKTIF);

        if (userGoals.Any(g => string.Equals(g.Name.Trim(), trimmedName, StringComparison.OrdinalIgnoreCase)))
            throw new BusinessException("Bu isimde aktif bir hedef zaten var");

        MoneyParser.TryParseToKurus(dto.TargetAmountText, out long targetKurus, out _);

        var goal = new SavingsGoal
        {
            UserId = userId,
            Name = trimmedName,
            TargetAmountKurus = targetKurus,
            SavedAmountKurus = 0,
            Status = GoalStatus.AKTIF,
            CreatedAt = _clock.UtcNow
        };

        await _uow.SavingsGoals.AddAsync(goal);
        await _uow.SaveChangesAsync();

        return _mapper.Map<SavingsGoalDto>(goal);
    }

    public async Task<GoalActionResultDto> AllocateAsync(string userId, string goalId, GoalAllocateDto dto)
    {
        var validation = await _allocateValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            throw BusinessException.FromValidation(validation);

        var goal = await _uow.SavingsGoals.FirstOrDefaultAsync(g => g.Id == goalId && g.UserId == userId);
        if (goal is null)
            throw new BusinessException("Hedef bulunamadı", 404);

        // FR-11.2: Tamamlanan hedefe para ayrılamaz
        if (goal.Status == GoalStatus.TAMAMLANDI)
            throw new BusinessException("Bu hedef tamamlandı, para ayrılamaz");

        MoneyParser.TryParseToKurus(dto.AmountText, out long amountKurus, out _);

        long availableKurus = await _reportService.GetAvailableBalanceKurusAsync(userId);
        if (amountKurus > availableKurus)
            throw new BusinessException("Yetersiz bakiye");

        long remainingGoalKurus = goal.TargetAmountKurus - goal.SavedAmountKurus;
        if (amountKurus > remainingGoalKurus)
            throw new BusinessException("Hedefin kalan tutarından fazla para ayrılamaz");

        goal.SavedAmountKurus += amountKurus;
        if (goal.SavedAmountKurus >= goal.TargetAmountKurus)
        {
            goal.SavedAmountKurus = goal.TargetAmountKurus;
            goal.Status = GoalStatus.TAMAMLANDI;
        }

        _uow.SavingsGoals.Update(goal);
        await _uow.SaveChangesAsync();

        var newlyEarned = new List<BadgeDto>();
        if (goal.Status == GoalStatus.TAMAMLANDI)
        {
            var badge = await _badgeService.CheckGoalHunterAsync(userId);
            if (badge is not null)
                newlyEarned.Add(badge);
        }

        var updatedBalance = await _reportService.GetAvailableBalanceAsync(userId);

        return new GoalActionResultDto
        {
            Goal = _mapper.Map<SavingsGoalDto>(goal),
            AvailableBalance = updatedBalance,
            NewlyEarnedBadges = newlyEarned
        };
    }

    public async Task<List<SavingsGoalDto>> GetGoalsAsync(string userId)
    {
        var goals = await _uow.SavingsGoals.GetAllAsync(g => g.UserId == userId);
        return goals
            .OrderBy(g => g.Status)
            .ThenByDescending(g => g.CreatedAt)
            .Select(g => _mapper.Map<SavingsGoalDto>(g))
            .ToList();
    }

    public async Task DeleteGoalAsync(string userId, string goalId)
    {
        var goal = await _uow.SavingsGoals.FirstOrDefaultAsync(g => g.Id == goalId && g.UserId == userId);
        if (goal is null)
            throw new BusinessException("Hedef bulunamadı", 404);

        _uow.SavingsGoals.Remove(goal);
        await _uow.SaveChangesAsync();
    }
}

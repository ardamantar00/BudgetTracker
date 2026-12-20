using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;

namespace BudgetTracker.Business.Abstract;

public interface IAuthService
{
    Task<UserProfileDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<ProfileOverviewDto> GetProfileOverviewAsync(string userId);
}

public interface ITransactionManager
{
    Task<TransactionActionResultDto> AddTransactionAsync(string userId, TransactionCreateDto dto);
    Task<TransactionActionResultDto> UpdateTransactionAsync(string userId, string transactionId, TransactionUpdateDto dto);
    Task<TransactionActionResultDto> DeleteTransactionAsync(string userId, string transactionId);
    Task<List<TransactionDto>> ListTransactionsAsync(string userId, TransactionFilterDto? filter = null);
    Task<TransactionDto?> GetByIdAsync(string userId, string transactionId);
    Task<int> CreateRecurringForMonthAsync(string userId, DateOnly? referenceDate = null);
}

public interface ILimitManager
{
    Task<BudgetLimitDto> SetLimitAsync(string userId, LimitUpsertDto dto);
    Task DeleteLimitAsync(string userId, Category category);
    Task<List<AlertDto>> CheckLimitsAsync(string userId, string month);
    Task<List<LimitOverviewRowDto>> GetLimitOverviewAsync(string userId, string month);
}

public interface IGoalManager
{
    Task<SavingsGoalDto> CreateGoalAsync(string userId, GoalCreateDto dto);
    Task<GoalActionResultDto> AllocateAsync(string userId, string goalId, GoalAllocateDto dto);
    Task<List<SavingsGoalDto>> GetGoalsAsync(string userId);
    Task DeleteGoalAsync(string userId, string goalId);
}

public interface IBadgeService
{
    Task<BadgeDto?> CheckDisciplinedBudgeterAsync(string userId, string completedMonth);
    Task<BadgeDto?> CheckGoalHunterAsync(string userId);
    Task<BadgeDto?> UpdateStreakAndCheckRegularRecorderAsync(string userId, DateOnly entryDate);
    Task<List<BadgeDto>> GetAllBadgesWithStatusAsync(string userId);
}

public interface IReportService
{
    Task<long> GetAvailableBalanceKurusAsync(string userId);
    Task<decimal> GetAvailableBalanceAsync(string userId);
    Task<MonthlySummaryDto> GetMonthlySummaryAsync(string userId, string month);
    Task<List<CategoryDistributionItemDto>> GetCategoryDistributionAsync(string userId, string month);
    Task<DailySpendSuggestionDto> GetDailySpendSuggestionAsync(string userId, string month);
    Task<DashboardOverviewDto> GetDashboardOverviewAsync(string userId, string? month = null);
}

public interface IBackupService
{
    Task<string> ExportJsonAsync(string userId);
    Task ImportJsonAsync(string userId, string jsonContent);
}

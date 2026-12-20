using System.Text.Json;
using AutoMapper;
using BudgetTracker.Business.Abstract;
using BudgetTracker.Business.Helpers;
using BudgetTracker.DataAccess.Abstract;
using BudgetTracker.Entities.Concrete;
using BudgetTracker.Entities.DTOs;

namespace BudgetTracker.Business.Concrete;

/// <summary>
/// FR-14: Oturumdaki kullanıcının işlem, limit, hedef ve rozet verilerini JSON olarak dışa aktarır ve geri yükler.
/// Şifre özeti ve diğer kullanıcıların verileri asla dışa aktarılmaz.
/// </summary>
public class BackupService : IBackupService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IDateTimeProvider _clock;

    public BackupService(IUnitOfWork uow, IMapper mapper, IDateTimeProvider clock)
    {
        _uow = uow;
        _mapper = mapper;
        _clock = clock;
    }

    public async Task<string> ExportJsonAsync(string userId)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new BusinessException("Kullanıcı bulunamadı", 404);

        var txs = await _uow.Transactions.GetAllAsync(t => t.UserId == userId);
        var limits = await _uow.BudgetLimits.GetAllAsync(l => l.UserId == userId);
        var goals = await _uow.SavingsGoals.GetAllAsync(g => g.UserId == userId);
        var badges = await _uow.Badges.GetAllAsync(b => b.UserId == userId);

        var payload = new BackupDataDto
        {
            Version = "1.0",
            ExportedAt = _clock.UtcNow,
            StreakCount = user.StreakCount,
            LastEntryDate = user.LastEntryDate,
            Transactions = _mapper.Map<List<BackupTransactionDto>>(txs),
            Limits = _mapper.Map<List<BackupLimitDto>>(limits),
            Goals = _mapper.Map<List<BackupGoalDto>>(goals),
            Badges = _mapper.Map<List<BackupBadgeDto>>(badges)
        };

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    public async Task ImportJsonAsync(string userId, string jsonContent)
    {
        if (string.IsNullOrWhiteSpace(jsonContent))
            throw new BusinessException("Yedek dosyası okunamadı");

        BackupDataDto? backup;
        try
        {
            backup = JsonSerializer.Deserialize<BackupDataDto>(jsonContent, JsonOptions);
        }
        catch
        {
            throw new BusinessException("Yedek dosyası okunamadı");
        }

        if (backup is null || backup.Transactions is null || backup.Limits is null || backup.Goals is null || backup.Badges is null)
            throw new BusinessException("Yedek dosyası okunamadı");

        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new BusinessException("Kullanıcı bulunamadı", 404);

        // Mevcut kullanıcı verilerini temizle ve yedektekilerle değiştir (FR-14.2)
        var oldTxs = await _uow.Transactions.GetAllAsync(t => t.UserId == userId);
        var oldLimits = await _uow.BudgetLimits.GetAllAsync(l => l.UserId == userId);
        var oldGoals = await _uow.SavingsGoals.GetAllAsync(g => g.UserId == userId);
        var oldBadges = await _uow.Badges.GetAllAsync(b => b.UserId == userId);

        _uow.Transactions.RemoveRange(oldTxs);
        _uow.BudgetLimits.RemoveRange(oldLimits);
        _uow.SavingsGoals.RemoveRange(oldGoals);
        _uow.Badges.RemoveRange(oldBadges);

        await _uow.SaveChangesAsync();

        var newTxs = backup.Transactions.Select(t =>
        {
            var entity = _mapper.Map<Transaction>(t);
            entity.Id = string.IsNullOrWhiteSpace(t.Id) ? Guid.NewGuid().ToString("N") : t.Id;
            entity.UserId = userId;
            return entity;
        }).ToList();

        var newLimits = backup.Limits
            .GroupBy(l => l.Category)
            .Select(g => new BudgetLimit
            {
                UserId = userId,
                Category = g.Key,
                MonthlyLimitKurus = g.Last().MonthlyLimitKurus
            }).ToList();

        var newGoals = backup.Goals.Select(g =>
        {
            var entity = _mapper.Map<SavingsGoal>(g);
            entity.Id = string.IsNullOrWhiteSpace(g.Id) ? Guid.NewGuid().ToString("N") : g.Id;
            entity.UserId = userId;
            return entity;
        }).ToList();

        var newBadges = backup.Badges
            .GroupBy(b => b.Code)
            .Select(g =>
            {
                var first = g.First();
                return new Badge
                {
                    UserId = userId,
                    Code = first.Code,
                    Name = first.Name,
                    Description = first.Description,
                    EarnedAt = first.EarnedAt
                };
            }).ToList();

        user.StreakCount = backup.StreakCount;
        user.LastEntryDate = backup.LastEntryDate;
        _uow.Users.Update(user);

        await _uow.Transactions.AddRangeAsync(newTxs);
        await _uow.BudgetLimits.AddRangeAsync(newLimits);
        await _uow.SavingsGoals.AddRangeAsync(newGoals);
        await _uow.Badges.AddRangeAsync(newBadges);

        await _uow.SaveChangesAsync();
    }
}

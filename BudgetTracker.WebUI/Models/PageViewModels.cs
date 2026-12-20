using System.Globalization;
using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;

namespace BudgetTracker.WebUI.Models;

public static class UiFormatHelper
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string FormatTl(decimal amount) => $"{amount.ToString("N2", Tr)} TL";

    public static string FormatMonthTitle(string yearMonth)
    {
        if (string.IsNullOrWhiteSpace(yearMonth)) return "";
        var parts = yearMonth.Split('-');
        if (parts.Length == 2 && int.TryParse(parts[0], out int y) && int.TryParse(parts[1], out int m))
        {
            var dt = new DateTime(y, m, 1);
            return dt.ToString("MMMM yyyy", Tr);
        }
        return yearMonth;
    }

    public static List<(string Value, string Label)> GetRecentMonths(int count = 12)
    {
        var list = new List<(string, string)>();
        var now = DateTime.Now;
        for (int i = 0; i < count; i++)
        {
            var d = now.AddMonths(-i);
            list.Add(($"{d.Year:D4}-{d.Month:D2}", d.ToString("MMMM yyyy", Tr)));
        }
        return list;
    }
}

public class TransactionsPageViewModel
{
    public List<TransactionDto> Transactions { get; set; } = new();
    public TransactionFilterDto Filter { get; set; } = new();
    public TransactionCreateDto NewTransaction { get; set; } = new()
    {
        Type = TransactionType.GIDER,
        Date = DateOnly.FromDateTime(DateTime.Now)
    };
    public bool HasActiveFilter => Filter.Category.HasValue || Filter.Type.HasValue || !string.IsNullOrWhiteSpace(Filter.Month);
    public decimal FilteredIncome => Transactions.Where(t => t.Type == TransactionType.GELIR).Sum(t => t.Amount);
    public decimal FilteredExpense => Transactions.Where(t => t.Type == TransactionType.GIDER).Sum(t => t.Amount);
}

public class LimitsPageViewModel
{
    public string SelectedMonth { get; set; } = $"{DateTime.Now.Year:D4}-{DateTime.Now.Month:D2}";
    public List<LimitOverviewRowDto> Rows { get; set; } = new();
    public List<AlertDto> Alerts { get; set; } = new();
}

public class GoalsPageViewModel
{
    public List<SavingsGoalDto> Goals { get; set; } = new();
    public SavingsGoalDto? SelectedGoal { get; set; }
    public decimal AvailableBalance { get; set; }
    public GoalCreateDto NewGoal { get; set; } = new();
}

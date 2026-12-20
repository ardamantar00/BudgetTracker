using BudgetTracker.Business.Abstract;
using BudgetTracker.Business.Helpers;
using BudgetTracker.Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebApi.Controllers;

[Route("api/[controller]")]
[Authorize]
public class ReportsController : BaseApiController
{
    private readonly IReportService _reportService;
    private readonly IDateTimeProvider _clock;

    public ReportsController(IReportService reportService, IDateTimeProvider clock)
    {
        _reportService = reportService;
        _clock = clock;
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<DashboardOverviewDto>>> Dashboard([FromQuery] string? month)
    {
        var data = await _reportService.GetDashboardOverviewAsync(CurrentUserId, month);
        return Ok(ApiResponse<DashboardOverviewDto>.Ok(data));
    }

    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<MonthlySummaryDto>>> Summary([FromQuery] string? month)
    {
        var targetMonth = string.IsNullOrWhiteSpace(month) ? MoneyParser.ToYearMonth(_clock.Today) : month;
        var data = await _reportService.GetMonthlySummaryAsync(CurrentUserId, targetMonth);
        return Ok(ApiResponse<MonthlySummaryDto>.Ok(data));
    }

    [HttpGet("distribution")]
    public async Task<ActionResult<ApiResponse<List<CategoryDistributionItemDto>>>> Distribution([FromQuery] string? month)
    {
        var targetMonth = string.IsNullOrWhiteSpace(month) ? MoneyParser.ToYearMonth(_clock.Today) : month;
        var data = await _reportService.GetCategoryDistributionAsync(CurrentUserId, targetMonth);
        return Ok(ApiResponse<List<CategoryDistributionItemDto>>.Ok(data));
    }

    [HttpGet("daily-limit")]
    public async Task<ActionResult<ApiResponse<DailySpendSuggestionDto>>> DailyLimit([FromQuery] string? month)
    {
        var targetMonth = string.IsNullOrWhiteSpace(month) ? MoneyParser.ToYearMonth(_clock.Today) : month;
        var data = await _reportService.GetDailySpendSuggestionAsync(CurrentUserId, targetMonth);
        return Ok(ApiResponse<DailySpendSuggestionDto>.Ok(data));
    }
}

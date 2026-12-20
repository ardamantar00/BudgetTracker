using BudgetTracker.Business.Abstract;
using BudgetTracker.Business.Helpers;
using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebApi.Controllers;

[Route("api/[controller]")]
[Authorize]
public class LimitsController : BaseApiController
{
    private readonly ILimitManager _limitManager;
    private readonly IDateTimeProvider _clock;

    public LimitsController(ILimitManager limitManager, IDateTimeProvider clock)
    {
        _limitManager = limitManager;
        _clock = clock;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<LimitOverviewRowDto>>>> GetOverview([FromQuery] string? month)
    {
        var targetMonth = string.IsNullOrWhiteSpace(month) ? MoneyParser.ToYearMonth(_clock.Today) : month;
        var rows = await _limitManager.GetLimitOverviewAsync(CurrentUserId, targetMonth);
        return Ok(ApiResponse<List<LimitOverviewRowDto>>.Ok(rows));
    }

    [HttpGet("alerts")]
    public async Task<ActionResult<ApiResponse<List<AlertDto>>>> GetAlerts([FromQuery] string? month)
    {
        var targetMonth = string.IsNullOrWhiteSpace(month) ? MoneyParser.ToYearMonth(_clock.Today) : month;
        var alerts = await _limitManager.CheckLimitsAsync(CurrentUserId, targetMonth);
        return Ok(ApiResponse<List<AlertDto>>.Ok(alerts));
    }

    [HttpPut]
    public async Task<ActionResult<ApiResponse<BudgetLimitDto>>> Upsert([FromBody] LimitUpsertDto dto)
    {
        var limit = await _limitManager.SetLimitAsync(CurrentUserId, dto);
        return Ok(ApiResponse<BudgetLimitDto>.Ok(limit, "Limit kaydedildi"));
    }

    [HttpDelete("{category}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Category category)
    {
        await _limitManager.DeleteLimitAsync(CurrentUserId, category);
        return Ok(ApiResponse<object>.Ok(new { }, "Limit kaldırıldı"));
    }
}

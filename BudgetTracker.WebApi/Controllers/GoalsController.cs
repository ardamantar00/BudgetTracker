using BudgetTracker.Business.Abstract;
using BudgetTracker.Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebApi.Controllers;

[Route("api/[controller]")]
[Authorize]
public class GoalsController : BaseApiController
{
    private readonly IGoalManager _goalManager;

    public GoalsController(IGoalManager goalManager)
    {
        _goalManager = goalManager;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<SavingsGoalDto>>>> GetAll()
    {
        var goals = await _goalManager.GetGoalsAsync(CurrentUserId);
        return Ok(ApiResponse<List<SavingsGoalDto>>.Ok(goals));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<SavingsGoalDto>>> Create([FromBody] GoalCreateDto dto)
    {
        var goal = await _goalManager.CreateGoalAsync(CurrentUserId, dto);
        return Ok(ApiResponse<SavingsGoalDto>.Ok(goal, "Hedef oluşturuldu"));
    }

    [HttpPost("{id}/allocate")]
    public async Task<ActionResult<ApiResponse<GoalActionResultDto>>> Allocate(string id, [FromBody] GoalAllocateDto dto)
    {
        var result = await _goalManager.AllocateAsync(CurrentUserId, id, dto);
        return Ok(ApiResponse<GoalActionResultDto>.Ok(result, "Hedefe para ayrıldı"));
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(string id)
    {
        await _goalManager.DeleteGoalAsync(CurrentUserId, id);
        return Ok(ApiResponse<object>.Ok(new { }, "Hedef silindi"));
    }
}

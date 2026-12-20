using BudgetTracker.Business.Abstract;
using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebApi.Controllers;

[Route("api/[controller]")]
[Authorize]
public class TransactionsController : BaseApiController
{
    private readonly ITransactionManager _transactionManager;

    public TransactionsController(ITransactionManager transactionManager)
    {
        _transactionManager = transactionManager;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<TransactionDto>>>> List(
        [FromQuery] Category? category,
        [FromQuery] TransactionType? type,
        [FromQuery] string? month)
    {
        var filter = new TransactionFilterDto { Category = category, Type = type, Month = month };
        var items = await _transactionManager.ListTransactionsAsync(CurrentUserId, filter);
        return Ok(ApiResponse<List<TransactionDto>>.Ok(items));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<TransactionDto>>> GetById(string id)
    {
        var tx = await _transactionManager.GetByIdAsync(CurrentUserId, id);
        if (tx is null)
            return NotFound(ApiResponse<TransactionDto>.Fail("İşlem bulunamadı"));

        return Ok(ApiResponse<TransactionDto>.Ok(tx));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<TransactionActionResultDto>>> Create([FromBody] TransactionCreateDto dto)
    {
        var result = await _transactionManager.AddTransactionAsync(CurrentUserId, dto);
        return Ok(ApiResponse<TransactionActionResultDto>.Ok(result, "İşlem eklendi"));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<TransactionActionResultDto>>> Update(string id, [FromBody] TransactionUpdateDto dto)
    {
        var result = await _transactionManager.UpdateTransactionAsync(CurrentUserId, id, dto);
        return Ok(ApiResponse<TransactionActionResultDto>.Ok(result, "İşlem güncellendi"));
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<TransactionActionResultDto>>> Delete(string id)
    {
        var result = await _transactionManager.DeleteTransactionAsync(CurrentUserId, id);
        return Ok(ApiResponse<TransactionActionResultDto>.Ok(result, "İşlem silindi"));
    }
}

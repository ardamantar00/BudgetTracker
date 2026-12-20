using BudgetTracker.Business.Abstract;
using BudgetTracker.Entities.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebApi.Controllers;

[Route("api/[controller]")]
[Authorize]
public class BackupController : BaseApiController
{
    private readonly IBackupService _backupService;

    public BackupController(IBackupService backupService)
    {
        _backupService = backupService;
    }

    [HttpGet("export")]
    public async Task<ActionResult<ApiResponse<string>>> Export()
    {
        var json = await _backupService.ExportJsonAsync(CurrentUserId);
        return Ok(ApiResponse<string>.Ok(json));
    }

    [HttpPost("import")]
    public async Task<ActionResult<ApiResponse<object>>> Import([FromBody] BackupImportRequest request)
    {
        await _backupService.ImportJsonAsync(CurrentUserId, request.JsonContent);
        return Ok(ApiResponse<object>.Ok(new { }, "Yedek geri yüklendi"));
    }
}

public class BackupImportRequest
{
    public string JsonContent { get; set; } = string.Empty;
}

using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;
using BudgetTracker.WebUI.Filters;
using BudgetTracker.WebUI.Models;
using BudgetTracker.WebUI.Services;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebUI.Controllers;

[RequireAuth]
public class LimitsController : Controller
{
    private readonly IBudgetApiClient _api;

    public LimitsController(IBudgetApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? month)
    {
        var selectedMonth = string.IsNullOrWhiteSpace(month)
            ? $"{DateTime.Now.Year:D4}-{DateTime.Now.Month:D2}"
            : month;

        var rowsRes = await _api.GetLimitsAsync(selectedMonth);
        if (!rowsRes.Success && string.IsNullOrWhiteSpace(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Login", "Auth");

        var alertsRes = await _api.GetAlertsAsync(selectedMonth);

        var vm = new LimitsPageViewModel
        {
            SelectedMonth = selectedMonth,
            Rows = rowsRes.Data ?? new List<LimitOverviewRowDto>(),
            Alerts = alertsRes.Data ?? new List<AlertDto>()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upsert(LimitUpsertDto dto, string? month)
    {
        var res = await _api.UpsertLimitAsync(dto);
        if (!res.Success)
            TempData["ErrorMessage"] = res.Message;
        else
            TempData["SuccessMessage"] = $"{dto.Category.ToDisplayName()} limiti güncellendi.";

        return RedirectToAction("Index", new { month });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Category category, string? month)
    {
        var res = await _api.DeleteLimitAsync(category);
        if (!res.Success)
            TempData["ErrorMessage"] = res.Message;
        else
            TempData["SuccessMessage"] = $"{category.ToDisplayName()} limiti kaldırıldı.";

        return RedirectToAction("Index", new { month });
    }
}

using BudgetTracker.Entities.DTOs;
using BudgetTracker.WebUI.Filters;
using BudgetTracker.WebUI.Models;
using BudgetTracker.WebUI.Services;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebUI.Controllers;

[RequireAuth]
public class GoalsController : Controller
{
    private readonly IBudgetApiClient _api;

    public GoalsController(IBudgetApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? selectedId)
    {
        var goalsRes = await _api.GetGoalsAsync();
        if (!goalsRes.Success && string.IsNullOrWhiteSpace(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Login", "Auth");

        var dashRes = await _api.GetDashboardAsync(null);
        var goals = goalsRes.Data ?? new List<SavingsGoalDto>();
        var selected = !string.IsNullOrWhiteSpace(selectedId)
            ? goals.FirstOrDefault(g => g.Id == selectedId) ?? goals.FirstOrDefault()
            : goals.FirstOrDefault();

        var vm = new GoalsPageViewModel
        {
            Goals = goals,
            SelectedGoal = selected,
            AvailableBalance = dashRes.Data?.Summary.AvailableBalance ?? 0m
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GoalCreateDto dto)
    {
        var res = await _api.CreateGoalAsync(dto);
        if (!res.Success)
        {
            TempData["ErrorMessage"] = res.Message;
            return RedirectToAction("Index");
        }

        TempData["SuccessMessage"] = $"\"{res.Data?.Name}\" hedefi oluşturuldu.";
        return RedirectToAction("Index", new { selectedId = res.Data?.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Allocate(string id, GoalAllocateDto dto)
    {
        var res = await _api.AllocateGoalAsync(id, dto);
        if (!res.Success)
        {
            TempData["ErrorMessage"] = res.Message;
            return RedirectToAction("Index", new { selectedId = id });
        }

        TempData["SuccessMessage"] = "Hedefe para ayrıldı.";
        if (res.Data?.NewlyEarnedBadges.Count > 0)
            TempData["BadgeMessage"] = "Yeni rozet: " + string.Join(", ", res.Data.NewlyEarnedBadges.Select(b => b.Name));

        return RedirectToAction("Index", new { selectedId = id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var res = await _api.DeleteGoalAsync(id);
        if (!res.Success)
            TempData["ErrorMessage"] = res.Message;
        else
            TempData["SuccessMessage"] = "Hedef silindi.";

        return RedirectToAction("Index");
    }
}

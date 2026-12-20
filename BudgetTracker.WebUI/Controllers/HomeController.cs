using BudgetTracker.Entities.DTOs;
using BudgetTracker.WebUI.Filters;
using BudgetTracker.WebUI.Services;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebUI.Controllers;

[RequireAuth]
public class HomeController : Controller
{
    private readonly IBudgetApiClient _api;

    public HomeController(IBudgetApiClient api)
    {
        _api = api;
    }

    public async Task<IActionResult> Index(string? month)
    {
        var result = await _api.GetDashboardAsync(month);
        if (!result.Success || result.Data is null)
        {
            if (string.IsNullOrWhiteSpace(HttpContext.Session.GetString("JwtToken")))
                return RedirectToAction("Login", "Auth");

            TempData["ErrorMessage"] = result.Message;
            return View(new DashboardOverviewDto());
        }

        return View(result.Data);
    }
}

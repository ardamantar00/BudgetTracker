using BudgetTracker.Entities.DTOs;
using BudgetTracker.Entities.Enums;
using BudgetTracker.WebUI.Filters;
using BudgetTracker.WebUI.Models;
using BudgetTracker.WebUI.Services;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebUI.Controllers;

[RequireAuth]
public class TransactionsController : Controller
{
    private readonly IBudgetApiClient _api;

    public TransactionsController(IBudgetApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index(Category? category, TransactionType? type, string? month)
    {
        var filter = new TransactionFilterDto { Category = category, Type = type, Month = month };
        var res = await _api.GetTransactionsAsync(filter);

        if (!res.Success && string.IsNullOrWhiteSpace(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Login", "Auth");

        var vm = new TransactionsPageViewModel
        {
            Transactions = res.Data ?? new List<TransactionDto>(),
            Filter = filter
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TransactionCreateDto dto)
    {
        var res = await _api.CreateTransactionAsync(dto);
        if (!res.Success)
        {
            TempData["ErrorMessage"] = res.Message;
            return RedirectToAction("Index");
        }

        TempData["SuccessMessage"] = "İşlem kaydedildi.";

        if (res.Data?.NewlyEarnedBadges.Count > 0)
            TempData["BadgeMessage"] = "Yeni rozet: " + string.Join(", ", res.Data.NewlyEarnedBadges.Select(b => b.Name));

        if (res.Data?.Alerts.Count > 0)
        {
            var topAlert = res.Data.Alerts.First();
            TempData[topAlert.Level == AlertLevel.KIRMIZI ? "ErrorMessage" : "WarningMessage"] = topAlert.Message;
        }

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, TransactionUpdateDto dto)
    {
        var res = await _api.UpdateTransactionAsync(id, dto);
        if (!res.Success)
        {
            TempData["ErrorMessage"] = res.Message;
            return RedirectToAction("Index");
        }

        TempData["SuccessMessage"] = "İşlem güncellendi.";
        if (res.Data?.Alerts.Count > 0)
        {
            var topAlert = res.Data.Alerts.First();
            TempData[topAlert.Level == AlertLevel.KIRMIZI ? "ErrorMessage" : "WarningMessage"] = topAlert.Message;
        }

        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var res = await _api.DeleteTransactionAsync(id);
        if (!res.Success)
            TempData["ErrorMessage"] = res.Message;
        else
            TempData["SuccessMessage"] = "İşlem silindi.";

        return RedirectToAction("Index");
    }
}

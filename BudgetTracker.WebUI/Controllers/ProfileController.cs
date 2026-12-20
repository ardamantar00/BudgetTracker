using System.Text;
using BudgetTracker.Entities.DTOs;
using BudgetTracker.WebUI.Filters;
using BudgetTracker.WebUI.Services;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebUI.Controllers;

[RequireAuth]
public class ProfileController : Controller
{
    private readonly IBudgetApiClient _api;

    public ProfileController(IBudgetApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var res = await _api.GetProfileAsync();
        if (!res.Success || res.Data is null)
        {
            if (string.IsNullOrWhiteSpace(HttpContext.Session.GetString("JwtToken")))
                return RedirectToAction("Login", "Auth");

            TempData["ErrorMessage"] = res.Message;
            return View(new ProfileOverviewDto());
        }

        return View(res.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Export()
    {
        var res = await _api.ExportBackupAsync();
        if (!res.Success || string.IsNullOrEmpty(res.Data))
        {
            TempData["ErrorMessage"] = res.Message;
            return RedirectToAction("Index");
        }

        var bytes = Encoding.UTF8.GetBytes(res.Data);
        var fileName = $"budget-tracker-yedek-{DateTime.Now:yyyyMMdd-HHmm}.json";
        return File(bytes, "application/json", fileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile? backupFile)
    {
        if (backupFile is null || backupFile.Length == 0)
        {
            TempData["ErrorMessage"] = "Yedek dosyası okunamadı";
            return RedirectToAction("Index");
        }

        using var reader = new StreamReader(backupFile.OpenReadStream(), Encoding.UTF8);
        var json = await reader.ReadToEndAsync();

        var res = await _api.ImportBackupAsync(json);
        if (!res.Success)
            TempData["ErrorMessage"] = res.Message;
        else
            TempData["SuccessMessage"] = "Yedek geri yüklendi";

        return RedirectToAction("Index");
    }
}

using BudgetTracker.Entities.DTOs;
using BudgetTracker.WebUI.Services;
using Microsoft.AspNetCore.Mvc;

namespace BudgetTracker.WebUI.Controllers;

public class AuthController : Controller
{
    private readonly IBudgetApiClient _api;

    public AuthController(IBudgetApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (!string.IsNullOrWhiteSpace(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Index", "Home");

        return View(new LoginDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var result = await _api.LoginAsync(dto);
        if (!result.Success || result.Data is null)
        {
            ViewBag.ErrorMessage = result.Message;
            return View(dto);
        }

        HttpContext.Session.SetString("JwtToken", result.Data.Token);
        HttpContext.Session.SetString("Username", result.Data.User.Username);
        HttpContext.Session.SetString("UserEmail", result.Data.User.Email);

        if (result.Data.RecurringCreatedCount > 0)
            TempData["InfoMessage"] = $"Bu ay için {result.Data.RecurringCreatedCount} tekrarlayan işlem otomatik eklendi.";

        if (result.Data.NewlyEarnedBadges.Count > 0)
            TempData["BadgeMessage"] = "Yeni rozet: " + string.Join(", ", result.Data.NewlyEarnedBadges.Select(b => b.Name));

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (!string.IsNullOrWhiteSpace(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Index", "Home");

        return View(new RegisterDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var result = await _api.RegisterAsync(dto);
        if (!result.Success)
        {
            ViewBag.ErrorMessage = result.Message;
            ViewBag.FieldErrors = result.Errors ?? new Dictionary<string, string[]>();
            return View(dto);
        }

        TempData["SuccessMessage"] = "Kayıt tamamlandı, giriş yapabilirsiniz";
        return RedirectToAction("Login");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }
}

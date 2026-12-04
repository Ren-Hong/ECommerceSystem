using ECommerceSystem.Application.Services;
using ECommerceSystem.Web.Areas.Auth.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Auth.Controllers;

[Area("Auth")]
[AllowAnonymous]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class RegisterController(AccountRegistrationService registration) : Controller
{
    [HttpGet("/Register")]
    public IActionResult Index() => View(new RegisterInput());

    [HttpPost("/Register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(RegisterInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(input);

        var result = await registration.RegisterAsync(input.Username, input.DisplayName, input.Password, cancellationToken);
        if (result == RegistrationResult.Created)
            return RedirectToAction("Index", "Login");

        ModelState.AddModelError(string.Empty, result == RegistrationResult.UsernameTaken
            ? "此帳號已被使用。"
            : "請確認帳號、顯示名稱與密碼。密碼需至少 8 個字元，且最多 72 個 UTF-8 位元組。");
        return View(input);
    }
}


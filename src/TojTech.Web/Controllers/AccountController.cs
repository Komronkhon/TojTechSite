using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TojTech.Web.Common;
using TojTech.Web.Security;
using TojTech.Web.Services;
using TojTech.Web.ViewModels;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Controllers;

/// <summary>Вход, регистрация и выход.</summary>
[Route("account")]
public class AccountController : Controller
{
    private readonly IAccountService _accounts;

    private readonly LoginThrottle _throttle;

    public AccountController(IAccountService accounts, LoginThrottle throttle)
    {
        _accounts = accounts;
        _throttle = throttle;
    }

    /// <summary>Вошедшему пользователю формы входа и регистрации не нужны.</summary>
    private bool IsSignedIn => User.Identity?.IsAuthenticated == true;

    private IActionResult GoTo(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index", "Home");

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null) =>
        IsSignedIn ? GoTo(returnUrl) : View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost("login"), ValidateAntiForgeryToken, EnableRateLimiting(SecurityExtensions.AuthPolicy)]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var ip = HttpContext.ClientIp();
        if (!_throttle.TryBegin(model.Email, ip))
        {
            ModelState.AddModelError(string.Empty, Tr("Слишком много неверных попыток. Попробуйте снова через 15 минут."));
            return View(model);
        }

        var result = await _accounts.ValidateCredentialsAsync(model.Email, model.Password);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Errors[0]);
            return View(model);
        }

        _throttle.Reset(model.Email, ip);
        await SignInAsync(result.Value!, model.RememberMe);

        if (Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);
        return result.Value!.Role == Models.UserRole.Admin
            ? RedirectToAction("Index", "Dashboard", new { area = "Admin" })
            : RedirectToAction("Index", "Home");
    }

    [HttpGet("register")]
    public IActionResult Register(string? returnUrl = null) =>
        IsSignedIn ? GoTo(returnUrl) : View(new RegisterViewModel { ReturnUrl = returnUrl });

    [HttpPost("register"), ValidateAntiForgeryToken, EnableRateLimiting(SecurityExtensions.AuthPolicy)]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _accounts.RegisterAsync(model);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(nameof(model.Email), error);
            return View(model);
        }

        await SignInAsync(result.Value!, isPersistent: false);
        TempData["Success"] = Tr("Добро пожаловать в TojTech, {0}!", result.Value!.FullName);
        return GoTo(model.ReturnUrl);
    }

    [Authorize]
    [HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [Authorize, HttpGet("password")]
    public IActionResult Password() => View(new ChangePasswordViewModel());

    [Authorize, HttpPost("password"), ValidateAntiForgeryToken, EnableRateLimiting(SecurityExtensions.AuthPolicy)]
    public async Task<IActionResult> Password(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = User.GetUserId();
        var ip = HttpContext.ClientIp();
        if (!_throttle.TryBegin($"id:{userId}", ip))
        {
            ModelState.AddModelError(string.Empty, Tr("Слишком много неверных попыток. Попробуйте снова через 15 минут."));
            return View(model);
        }

        var result = await _accounts.ChangePasswordAsync(userId, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), result.Errors[0]);
            return View(model);
        }

        _throttle.Reset($"id:{userId}", ip);
        await SignInAsync(result.Value!, isPersistent: false);
        TempData["Success"] = Tr("Пароль изменён. На других устройствах нужно войти заново.");
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("access-denied")]
    public IActionResult AccessDenied() => View();

    private Task SignInAsync(Models.User user, bool isPersistent) =>
        HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            _accounts.CreatePrincipal(user),
            new AuthenticationProperties
            {
                IsPersistent = isPersistent,
                ExpiresUtc = isPersistent ? DateTimeOffset.UtcNow.AddDays(14) : null
            });
}

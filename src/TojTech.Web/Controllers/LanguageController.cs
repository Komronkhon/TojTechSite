using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Localization;

namespace TojTech.Web.Controllers;

/// <summary>Переключение языка сайта: выбор запоминается в cookie на год.</summary>
public class LanguageController : Controller
{
    [HttpGet("lang/{code}")]
    public IActionResult Set(string code, string? returnUrl)
    {
        Response.Cookies.Append(Translator.CookieName, Translator.Normalize(code), new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            HttpOnly = true,
            SameSite = SameSiteMode.Lax
        });
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}

using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Common;
using TojTech.Web.Services;

namespace TojTech.Web.Areas.Admin.Controllers;

/// <summary>Список пользователей и блокировка.</summary>
public class UsersController : AdminControllerBase
{
    private readonly IAccountService _accounts;

    public UsersController(IAccountService accounts) => _accounts = accounts;

    public async Task<IActionResult> Index() => View(await _accounts.GetAllAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetBlocked(int id, bool blocked)
    {
        ShowResult(await _accounts.SetBlockedAsync(id, blocked, User.GetUserId()),
            blocked ? "Пользователь заблокирован." : "Пользователь разблокирован.");
        return RedirectToAction(nameof(Index));
    }
}

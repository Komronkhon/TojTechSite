using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Common;

namespace TojTech.Web.Areas.Admin.Controllers;

/// <summary>Базовый класс контроллеров админ-панели: доступ только для роли Admin.</summary>
[Area("Admin")]
[Authorize(Roles = "Admin")]
public abstract class AdminControllerBase : Controller
{
    protected void ShowResult(ServiceResult result, string successMessage)
    {
        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = string.Join(" ", result.Errors);
    }

    protected void AddErrors(ServiceResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
    }
}

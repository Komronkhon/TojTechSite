using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Models;
using TojTech.Web.Services;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Areas.Admin.Controllers;

/// <summary>Управление брендами.</summary>
public class BrandsController : AdminControllerBase
{
    private readonly IDirectoryService _directory;

    public BrandsController(IDirectoryService directory) => _directory = directory;

    public async Task<IActionResult> Index() => View(await _directory.GetBrandsAsync());

    public IActionResult Create() => View("Edit", new Brand());

    public async Task<IActionResult> Edit(int id)
    {
        var brand = await _directory.GetBrandAsync(id);
        return brand is null ? NotFound() : View(brand);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Brand model)
    {
        ModelState.Remove(nameof(Brand.Products));
        if (ModelState.IsValid)
        {
            var result = await _directory.SaveBrandAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = Tr("Бренд «{0}» сохранён.", model.Name);
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }
        return View("Edit", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        ShowResult(await _directory.DeleteBrandAsync(id), Tr("Бренд удалён."));
        return RedirectToAction(nameof(Index));
    }
}

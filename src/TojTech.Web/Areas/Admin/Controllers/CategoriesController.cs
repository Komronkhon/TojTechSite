using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Models;
using TojTech.Web.Services;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Areas.Admin.Controllers;

/// <summary>Управление категориями.</summary>
public class CategoriesController : AdminControllerBase
{
    private readonly IDirectoryService _directory;

    public CategoriesController(IDirectoryService directory) => _directory = directory;

    public async Task<IActionResult> Index()
    {
        ViewBag.Counts = await _directory.GetCategoryCountsAsync();
        return View(await _directory.GetCategoriesAsync());
    }

    public IActionResult Create() => View("Edit", new Category());

    public async Task<IActionResult> Edit(int id)
    {
        var category = await _directory.GetCategoryAsync(id);
        return category is null ? NotFound() : View(category);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Category model)
    {
        ModelState.Remove(nameof(Category.Products));
        if (ModelState.IsValid)
        {
            var result = await _directory.SaveCategoryAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = Tr("Категория «{0}» сохранена.", model.Name);
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }
        return View("Edit", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        ShowResult(await _directory.DeleteCategoryAsync(id), Tr("Категория удалена."));
        return RedirectToAction(nameof(Index));
    }
}

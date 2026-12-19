using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Common;
using TojTech.Web.Services;
using TojTech.Web.ViewModels;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.Areas.Admin.Controllers;

/// <summary>Управление товарами.</summary>
public class ProductsController : AdminControllerBase
{
    private readonly IProductService _products;
    private readonly IDirectoryService _directory;

    public ProductsController(IProductService products, IDirectoryService directory)
    {
        _products = products;
        _directory = directory;
    }

    public async Task<IActionResult> Index([FromQuery] ProductFilter filter)
    {
        ViewBag.Categories = await _directory.GetCategoriesAsync();
        ViewBag.Filter = filter;
        return View(await _products.GetPagedAsync(filter));
    }

    public async Task<IActionResult> Create() => View("Edit", await _products.CreateFormAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductEditViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _products.CreateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = Tr("Товар «{0}» добавлен.", result.Value!.Name);
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }

        await _products.FillListsAsync(model);
        return View("Edit", model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _products.EditFormAsync(id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductEditViewModel model)
    {
        model.Id = id;
        if (ModelState.IsValid)
        {
            var result = await _products.UpdateAsync(model);
            if (result.Succeeded)
            {
                TempData["Success"] = Tr("Товар «{0}» сохранён.", model.Name);
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }

        await _products.FillListsAsync(model);
        return View(model);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var product = await _products.GetAsync(id);
        return product is null ? NotFound() : View(product);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _products.DeleteAsync(id);
        if (result.Succeeded)
            TempData["Success"] = result.Value;
        else
            TempData["Error"] = string.Join(" ", result.Errors);
        return RedirectToAction(nameof(Index));
    }
}

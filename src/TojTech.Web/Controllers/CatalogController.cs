using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Common;
using TojTech.Web.Services;

namespace TojTech.Web.Controllers;

/// <summary>Каталог: список товаров с фильтрами и карточка товара.</summary>
public class CatalogController : Controller
{
    private readonly ICatalogService _catalog;
    private readonly ICartService _cart;

    public CatalogController(ICatalogService catalog, ICartService cart)
    {
        _catalog = catalog;
        _cart = cart;
    }

    // GET /catalog, /catalog/smartphones?search=iphone&sort=1&page=2
    [Route("catalog/{category?}")]
    public async Task<IActionResult> Index(string? category, [FromQuery] ProductFilter filter)
    {
        filter.Category = category ?? filter.Category;
        var model = await _catalog.SearchAsync(filter);
        return View(model);
    }

    // GET /product/5
    [Route("product/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _catalog.GetProductDetailsAsync(id, _cart.GetQuantity(id));
        return model is null ? NotFound() : View(model);
    }
}

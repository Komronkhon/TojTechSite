using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Services;

namespace TojTech.Web.Controllers;

/// <summary>Главная страница, «О магазине» и страницы ошибок.</summary>
public class HomeController : Controller
{
    private readonly ICatalogService _catalog;

    public HomeController(ICatalogService catalog) => _catalog = catalog;

    public async Task<IActionResult> Index() => View(await _catalog.GetHomeAsync());

    [Route("about")]
    public IActionResult About() => View();

    [Route("error")]
    public IActionResult Error()
    {
        ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }

    [Route("status/{code:int}")]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;
        return View(code);
    }
}

using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Services;
using TojTech.Web.ViewModels;

namespace TojTech.Web.Controllers;

/// <summary>Главная страница, «О магазине» и страницы ошибок.</summary>
public class HomeController : Controller
{
    private readonly ICatalogService _catalog;

    public HomeController(ICatalogService catalog) => _catalog = catalog;

    public async Task<IActionResult> Index() => View(await _catalog.GetHomeAsync());

    [Route("about")]
    public IActionResult About() => View();

    /// <summary>Авторы и лицензии фотографий товаров (читается из images/products/CREDITS.md).</summary>
    [Route("about/photos")]
    public IActionResult Photos([FromServices] IWebHostEnvironment env)
    {
        var file = Path.Combine(env.WebRootPath, "images", "products", "CREDITS.md");
        var credits = new List<PhotoCredit>();
        if (System.IO.File.Exists(file))
        {
            foreach (var line in System.IO.File.ReadLines(file))
            {
                var cells = line.Split('|', StringSplitOptions.TrimEntries);
                // Строка таблицы: | файл | автор | лицензия | источник |
                if (cells.Length >= 6 && cells[1].EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                    credits.Add(new PhotoCredit(cells[1], CleanAuthor(cells[2]), cells[3], cells[4]));
            }
        }
        return View(credits);
    }

    /// <summary>Убирает из подписи автора служебные пометки Википедии: «— », «(talk)».</summary>
    private static string CleanAuthor(string author) =>
        System.Text.RegularExpressions.Regex.Replace(author, @"^[—\-\s]+|\s*\((talk|обсуждение)\)\s*$", "").Trim();

    [Route("error")]
    public IActionResult Error()
    {
        ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }

    [Route("status/{code:int:range(400,599)}")]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;
        return View(code);
    }
}

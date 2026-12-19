using Microsoft.AspNetCore.Mvc;
using TojTech.Web.Repositories;

namespace TojTech.Web.Controllers;

/// <summary>Выпадающее меню «Каталог» в шапке сайта — список категорий из БД.</summary>
public class CategoryMenuViewComponent : ViewComponent
{
    private readonly ICategoryRepository _categories;

    public CategoryMenuViewComponent(ICategoryRepository categories) => _categories = categories;

    public async Task<IViewComponentResult> InvokeAsync() => View(await _categories.GetAllAsync());
}

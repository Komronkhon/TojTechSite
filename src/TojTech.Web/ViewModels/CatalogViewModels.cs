using TojTech.Web.Common;
using TojTech.Web.Models;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.ViewModels;

/// <summary>Данные главной страницы.</summary>
public class HomeViewModel
{
    public List<Category> Categories { get; init; } = new();
    public Dictionary<int, int> CategoryCounts { get; init; } = new();
    public List<Product> Featured { get; init; } = new();
    public List<Product> Newest { get; init; } = new();
}

/// <summary>Данные страницы каталога: фильтр, найденные товары и справочники для боковой панели.</summary>
public class CatalogViewModel
{
    public ProductFilter Filter { get; init; } = new();
    public PagedResult<Product> Result { get; init; } = new();
    public List<Category> Categories { get; init; } = new();
    public Dictionary<int, int> CategoryCounts { get; init; } = new();
    public List<Brand> Brands { get; init; } = new();
    public Category? CurrentCategory { get; init; }

    public string Title =>
        (CurrentCategory is null ? null : TojTech.Web.Localization.Translator.TrContent(CurrentCategory.Name))
        ?? (Filter.Search is not null ? TojTech.Web.Localization.Translator.Tr("Результаты поиска: «{0}»", Filter.Search) : TojTech.Web.Localization.Translator.Tr("Каталог техники"));
}

/// <summary>Данные карточки товара.</summary>
public class ProductDetailsViewModel
{
    public Product Product { get; init; } = null!;
    public List<Product> Similar { get; init; } = new();
    public int QuantityInCart { get; init; }
}

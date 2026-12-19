using TojTech.Web.Common;
using TojTech.Web.Repositories;
using TojTech.Web.ViewModels;

namespace TojTech.Web.Services;

/// <summary>Собирает данные для страниц каталога из нескольких репозиториев.</summary>
public class CatalogService : ICatalogService
{
    private readonly IProductRepository _products;
    private readonly ICategoryRepository _categories;
    private readonly IBrandRepository _brands;

    public CatalogService(IProductRepository products, ICategoryRepository categories, IBrandRepository brands)
    {
        _products = products;
        _categories = categories;
        _brands = brands;
    }

    public async Task<HomeViewModel> GetHomeAsync() => new()
    {
        Categories = await _categories.GetAllAsync(),
        CategoryCounts = await _categories.GetProductCountsAsync(),
        Featured = await _products.GetFeaturedAsync(8),
        Newest = await _products.GetNewestAsync(8)
    };

    public async Task<CatalogViewModel> SearchAsync(ProductFilter filter)
    {
        filter.Normalize();
        filter.IncludeInactive = false;

        var currentCategory = string.IsNullOrEmpty(filter.Category)
            ? null
            : await _categories.GetBySlugAsync(filter.Category);

        // Неизвестная категория в адресе — показываем весь каталог
        if (currentCategory is null)
            filter.Category = null;

        var result = await _products.SearchAsync(filter);

        // Если запрошена страница за пределами результатов — показываем последнюю
        if (result.Items.Count == 0 && result.TotalCount > 0 && filter.Page > 1)
        {
            filter.Page = result.TotalPages;
            result = await _products.SearchAsync(filter);
        }

        return new CatalogViewModel
        {
            Filter = filter,
            Result = result,
            Categories = await _categories.GetAllAsync(),
            CategoryCounts = await _categories.GetProductCountsAsync(),
            Brands = await _brands.GetAllAsync(),
            CurrentCategory = currentCategory
        };
    }

    public async Task<ProductDetailsViewModel?> GetProductDetailsAsync(int productId, int quantityInCart)
    {
        var product = await _products.GetByIdAsync(productId);
        if (product is null || !product.IsActive)
            return null;

        return new ProductDetailsViewModel
        {
            Product = product,
            Similar = await _products.GetSimilarAsync(product, 4),
            QuantityInCart = quantityInCart
        };
    }
}

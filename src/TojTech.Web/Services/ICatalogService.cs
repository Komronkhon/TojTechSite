using TojTech.Web.Common;
using TojTech.Web.ViewModels;

namespace TojTech.Web.Services;

/// <summary>Каталог для покупателей: главная страница, поиск, карточка товара.</summary>
public interface ICatalogService
{
    Task<HomeViewModel> GetHomeAsync();
    Task<CatalogViewModel> SearchAsync(ProductFilter filter);
    Task<ProductDetailsViewModel?> GetProductDetailsAsync(int productId, int quantityInCart);
}

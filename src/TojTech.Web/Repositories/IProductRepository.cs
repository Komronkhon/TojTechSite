using TojTech.Web.Common;
using TojTech.Web.Models;

namespace TojTech.Web.Repositories;

/// <summary>Доступ к таблице товаров.</summary>
public interface IProductRepository
{
    Task<PagedResult<Product>> SearchAsync(ProductFilter filter);
    Task<Product?> GetByIdAsync(int id);
    Task<List<Product>> GetByIdsAsync(IReadOnlyCollection<int> ids);
    Task<List<Product>> GetFeaturedAsync(int count);
    Task<List<Product>> GetNewestAsync(int count);
    Task<List<Product>> GetSimilarAsync(Product product, int count);
    Task<bool> SkuExistsAsync(string sku, int? exceptProductId);
    Task<bool> HasOrdersAsync(int productId);
    Task<int> CountAsync();
    Task<int> CountLowStockAsync(int threshold);
    void Add(Product product);
    void Remove(Product product);
}

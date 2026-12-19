using TojTech.Web.ViewModels;

namespace TojTech.Web.Services;

/// <summary>Корзина текущего посетителя (хранится в сессии).</summary>
public interface ICartService
{
    IReadOnlyList<CartLine> GetLines();
    int GetTotalQuantity();
    int GetQuantity(int productId);
    Task<string?> AddAsync(int productId, int quantity);
    Task UpdateAsync(int productId, int quantity);
    void Remove(int productId);
    void Clear();
    Task<CartViewModel> GetCartAsync();
}

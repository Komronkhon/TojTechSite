using TojTech.Web.Common;
using TojTech.Web.Models;

namespace TojTech.Web.Repositories;

/// <summary>Доступ к таблицам заказов и строк заказов.</summary>
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int id);
    Task<List<Order>> GetByUserAsync(int userId);
    Task<PagedResult<Order>> GetPagedAsync(OrderStatus? status, int page, int pageSize);
    Task<List<Order>> GetRecentAsync(int count);
    Task<int> CountAsync(OrderStatus? status = null);
    Task<int> CountNewByUserAsync(int userId);
    Task<decimal> GetRevenueAsync();
    void Add(Order order);
}

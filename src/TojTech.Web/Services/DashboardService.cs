using Microsoft.Extensions.Options;
using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.Repositories;
using TojTech.Web.ViewModels;

namespace TojTech.Web.Services;

public class DashboardService : IDashboardService
{
    private readonly IProductRepository _products;
    private readonly IOrderRepository _orders;
    private readonly IUserRepository _users;
    private readonly ShopSettings _settings;

    public DashboardService(IProductRepository products, IOrderRepository orders, IUserRepository users,
                            IOptions<ShopSettings> settings)
    {
        _products = products;
        _orders = orders;
        _users = users;
        _settings = settings.Value;
    }

    public async Task<DashboardViewModel> GetAsync()
    {
        var counts = new Dictionary<OrderStatus, int>();
        foreach (var status in Enum.GetValues<OrderStatus>())
            counts[status] = await _orders.CountAsync(status);

        return new DashboardViewModel
        {
            ProductsCount = await _products.CountAsync(),
            OrdersCount = await _orders.CountAsync(),
            NewOrdersCount = counts[OrderStatus.New],
            UsersCount = await _users.CountAsync(),
            LowStockCount = await _products.CountLowStockAsync(_settings.LowStockThreshold),
            Revenue = await _orders.GetRevenueAsync(),
            StatusCounts = counts,
            RecentOrders = await _orders.GetRecentAsync(8)
        };
    }
}

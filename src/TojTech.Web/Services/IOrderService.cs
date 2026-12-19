using TojTech.Web.Common;
using TojTech.Web.Models;
using TojTech.Web.ViewModels;

namespace TojTech.Web.Services;

/// <summary>Оформление заказов и управление ими.</summary>
public interface IOrderService
{
    Task<ServiceResult<Order>> PlaceOrderAsync(int userId, CheckoutViewModel form, IReadOnlyList<CartLine> lines);
    Task<List<Order>> GetUserOrdersAsync(int userId);
    Task<Order?> GetUserOrderAsync(int userId, int orderId);
    Task<ServiceResult> CancelByCustomerAsync(int userId, int orderId);

    Task<AdminOrdersViewModel> GetAdminListAsync(OrderStatus? status, int page);
    Task<AdminOrderDetailsViewModel?> GetAdminDetailsAsync(int orderId);
    Task<ServiceResult> ChangeStatusAsync(int orderId, OrderStatus newStatus);
}

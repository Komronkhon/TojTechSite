using TojTech.Web.Models;

namespace TojTech.Web.Services;

/// <summary>
/// Жизненный цикл заказа: из какого статуса в какой можно перейти.
///   Новый → Подтверждён → Отправлен → Доставлен
///   Новый / Подтверждён → Отменён
/// Доставленный и отменённый заказы — конечные, их статус больше не меняется.
/// </summary>
public static class OrderWorkflow
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Transitions = new()
    {
        [OrderStatus.New] = new[] { OrderStatus.Confirmed, OrderStatus.Cancelled },
        [OrderStatus.Confirmed] = new[] { OrderStatus.Shipped, OrderStatus.Cancelled },
        [OrderStatus.Shipped] = new[] { OrderStatus.Delivered },
        [OrderStatus.Delivered] = Array.Empty<OrderStatus>(),
        [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
    };

    public static IReadOnlyList<OrderStatus> GetAllowedTransitions(OrderStatus from) => Transitions[from];

    public static bool CanChange(OrderStatus from, OrderStatus to) => Transitions[from].Contains(to);

    /// <summary>Покупатель может сам отменить только ещё не подтверждённый заказ.</summary>
    public static bool CustomerCanCancel(OrderStatus status) => status == OrderStatus.New;
}

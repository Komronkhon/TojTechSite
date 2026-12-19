using System.ComponentModel.DataAnnotations;
using TojTech.Web.Common;
using TojTech.Web.Models;

namespace TojTech.Web.ViewModels;

/// <summary>Форма оформления заказа.</summary>
public class CheckoutViewModel
{
    [Display(Name = "Имя и фамилия")]
    [Required(ErrorMessage = "Укажите имя получателя")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Имя должно содержать от 2 до 150 символов")]
    public string CustomerName { get; set; } = string.Empty;

    [Display(Name = "Телефон")]
    [Required(ErrorMessage = "Укажите номер телефона")]
    [RegularExpression(@"^\+?[0-9\s\-()]{9,20}$", ErrorMessage = "Введите номер в формате +992 XX XXX XX XX")]
    public string Phone { get; set; } = string.Empty;

    [Display(Name = "Город")]
    [Required(ErrorMessage = "Укажите город")]
    [StringLength(100)]
    public string City { get; set; } = "Худжанд";

    [Display(Name = "Адрес доставки")]
    [Required(ErrorMessage = "Укажите адрес доставки")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Адрес должен содержать от 5 до 300 символов")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Комментарий к заказу")]
    [StringLength(500)]
    public string? Comment { get; set; }

    [Display(Name = "Способ оплаты")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

    /// <summary>Содержимое корзины для правой колонки (не приходит из формы).</summary>
    public CartViewModel? Cart { get; set; }

    public static readonly string[] Cities =
        { "Худжанд", "Душанбе", "Бохтар", "Куляб", "Истаравшан", "Пенджикент", "Исфара", "Канибадам", "Турсунзаде", "Хорог" };
}

/// <summary>Список заказов для админ-панели.</summary>
public class AdminOrdersViewModel
{
    public PagedResult<Order> Result { get; init; } = new();
    public OrderStatus? Status { get; init; }
    public Dictionary<OrderStatus, int> StatusCounts { get; init; } = new();
}

/// <summary>Карточка заказа в админ-панели.</summary>
public class AdminOrderDetailsViewModel
{
    public Order Order { get; init; } = null!;
    public IReadOnlyList<OrderStatus> AllowedStatuses { get; init; } = Array.Empty<OrderStatus>();
}

/// <summary>Показатели на главной странице админ-панели.</summary>
public class DashboardViewModel
{
    public int ProductsCount { get; init; }
    public int OrdersCount { get; init; }
    public int NewOrdersCount { get; init; }
    public int UsersCount { get; init; }
    public int LowStockCount { get; init; }
    public decimal Revenue { get; init; }
    public Dictionary<OrderStatus, int> StatusCounts { get; init; } = new();
    public List<Order> RecentOrders { get; init; } = new();
}

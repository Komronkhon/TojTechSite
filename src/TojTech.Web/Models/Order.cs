using System.ComponentModel.DataAnnotations;

namespace TojTech.Web.Models;

/// <summary>Заказ покупателя.</summary>
public class Order
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public OrderStatus Status { get; set; } = OrderStatus.New;

    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

    [Required, StringLength(150)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Comment { get; set; }

    /// <summary>Стоимость доставки в сомони.</summary>
    public decimal DeliveryCost { get; set; }

    /// <summary>Итоговая сумма заказа (товары + доставка).</summary>
    public decimal Total { get; set; }

    public List<OrderItem> Items { get; set; } = new();

    /// <summary>Номер заказа для покупателя, например "TT-000015".</summary>
    public string Number => $"TT-{Id:D6}";

    public decimal ItemsTotal => Items.Sum(i => i.UnitPrice * i.Quantity);
}

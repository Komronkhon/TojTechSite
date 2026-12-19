using System.ComponentModel.DataAnnotations;

namespace TojTech.Web.Models;

/// <summary>Строка заказа. Название и цена копируются на момент покупки,
/// чтобы последующее изменение товара не меняло старые заказы.</summary>
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    [Required, StringLength(200)]
    public string ProductName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}

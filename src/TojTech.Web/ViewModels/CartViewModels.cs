namespace TojTech.Web.ViewModels;

/// <summary>Строка корзины, хранимая в сессии: только код товара и количество.</summary>
public class CartLine
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>Строка корзины для отображения (с актуальными названием и ценой из БД).</summary>
public class CartItemViewModel
{
    public int ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? ImageUrl { get; init; }
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public int Stock { get; init; }
    public decimal LineTotal => UnitPrice * Quantity;
}

/// <summary>Корзина целиком с итогами.</summary>
public class CartViewModel
{
    public List<CartItemViewModel> Items { get; init; } = new();
    public List<string> Warnings { get; init; } = new();
    public decimal ItemsTotal { get; init; }
    public decimal DeliveryCost { get; init; }
    public decimal FreeDeliveryFrom { get; init; }
    public decimal Total => ItemsTotal + DeliveryCost;
    public int TotalQuantity => Items.Sum(i => i.Quantity);
    public bool IsEmpty => Items.Count == 0;
    public decimal LeftForFreeDelivery => Math.Max(0, FreeDeliveryFrom - ItemsTotal);
}

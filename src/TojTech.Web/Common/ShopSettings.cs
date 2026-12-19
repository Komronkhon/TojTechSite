namespace TojTech.Web.Common;

/// <summary>Настройки магазина из раздела "Shop" файла appsettings.json.</summary>
public class ShopSettings
{
    public const string SectionName = "Shop";

    public string Name { get; set; } = "TojTech";
    public string Phone { get; set; } = "+992(92)000-00-00";
    public string Email { get; set; } = "info@tojtech.tj";
    public string Address { get; set; } = "г. Худжанд, ул. Ленина, 1";

    /// <summary>Стоимость доставки, если сумма заказа меньше порога бесплатной доставки.</summary>
    public decimal DeliveryCost { get; set; } = 30;

    /// <summary>С какой суммы заказа доставка бесплатна.</summary>
    public decimal FreeDeliveryFrom { get; set; } = 3000;

    /// <summary>Максимум одинаковых товаров в одном заказе.</summary>
    public int MaxQuantityPerItem { get; set; } = 10;

    /// <summary>Сколько неподтверждённых заказов может быть у одного покупателя.</summary>
    public int MaxNewOrdersPerUser { get; set; } = 5;

    /// <summary>Порог «мало на складе» для админ-панели.</summary>
    public int LowStockThreshold { get; set; } = 3;

    public decimal CalculateDelivery(decimal itemsTotal) =>
        itemsTotal <= 0 || itemsTotal >= FreeDeliveryFrom ? 0 : DeliveryCost;
}

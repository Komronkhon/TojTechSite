using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using TojTech.Web.Localization;

namespace TojTech.Web.Common;

/// <summary>Помощники для вывода данных на страницах.</summary>
public static class DisplayExtensions
{
    private static readonly NumberFormatInfo MoneyFormat = new()
    {
        NumberGroupSeparator = " ",
        NumberDecimalSeparator = ",",
        NumberGroupSizes = new[] { 3 }
    };

    /// <summary>12499.5m → "12 499,50 смн"; 12499m → "12 499 смн".</summary>
    public static string ToSomoni(this decimal amount)
    {
        var format = amount == decimal.Truncate(amount) ? "#,0" : "#,0.00";
        return amount.ToString(format, MoneyFormat) + " " + Translator.Tr("смн");
    }

    /// <summary>Название значения перечисления из атрибута [Display] на языке сайта.</summary>
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        var name = member?.GetCustomAttribute<DisplayAttribute>()?.GetName();
        return name is null ? value.ToString() : Translator.Tr(name);
    }

    /// <summary>«1 товар», «3 товара», «7 товаров» (и «1 product», «7 products», «7 мол»).</summary>
    public static string ProductsCount(int count) => Translator.Lang switch
    {
        "en" => count == 1 ? "1 product" : $"{count} products",
        "tg" => $"{count} мол",
        _ => $"{count} " + (count % 10 == 1 && count % 100 != 11 ? "товар"
                          : count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14 ? "товара"
                          : "товаров")
    };

    /// <summary>Перевод времени UTC в местное время Таджикистана (UTC+5).</summary>
    public static DateTime ToLocalTj(this DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(5);
}

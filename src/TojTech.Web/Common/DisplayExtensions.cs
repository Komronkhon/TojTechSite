using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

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
        return amount.ToString(format, MoneyFormat) + " смн";
    }

    /// <summary>Возвращает русское название значения перечисления из атрибута [Display].</summary>
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }

    /// <summary>Перевод времени UTC в местное время Таджикистана (UTC+5).</summary>
    public static DateTime ToLocalTj(this DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(5);
}

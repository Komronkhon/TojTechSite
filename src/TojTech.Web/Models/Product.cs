using System.ComponentModel.DataAnnotations;
using TojTech.Web.Localization;

namespace TojTech.Web.Models;

/// <summary>Товар интернет-магазина.</summary>
public class Product
{
    public int Id { get; set; }

    /// <summary>Название на русском языке (обязательно).</summary>
    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Название на английском языке (необязательно).</summary>
    [StringLength(200)]
    public string? NameEn { get; set; }

    /// <summary>Название на таджикском языке (необязательно).</summary>
    [StringLength(200)]
    public string? NameTg { get; set; }

    /// <summary>
    /// Название на языке сайта. Если перевода нет, показывается русское название
    /// (для товаров начального каталога — с переводом из словаря).
    /// </summary>
    public string DisplayName => Translator.Lang switch
    {
        "en" when !string.IsNullOrWhiteSpace(NameEn) => NameEn,
        "tg" when !string.IsNullOrWhiteSpace(NameTg) => NameTg,
        "ru" => Name,
        _ => Translator.TrContent(Name)
    };

    /// <summary>Артикул (уникальный код товара).</summary>
    [Required, StringLength(50)]
    public string Sku { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    /// <summary>Характеристики: каждая строка в формате "Название: значение".</summary>
    [StringLength(4000)]
    public string? Specifications { get; set; }

    /// <summary>Текущая цена в сомони (TJS).</summary>
    public decimal Price { get; set; }

    /// <summary>Старая цена — заполняется, если на товар действует скидка.</summary>
    public decimal? OldPrice { get; set; }

    /// <summary>Количество единиц на складе.</summary>
    public int Stock { get; set; }

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    /// <summary>Показывать товар на главной странице.</summary>
    public bool IsFeatured { get; set; }

    /// <summary>Товар виден покупателям (false — скрыт, но не удалён).</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int BrandId { get; set; }
    public Brand? Brand { get; set; }

    /// <summary>
    /// Версия строки для защиты от одновременного изменения остатка.
    /// В PostgreSQL сопоставляется системному столбцу xmin.
    /// </summary>
    public uint Version { get; set; }

    public bool InStock => Stock > 0;

    /// <summary>Процент скидки, если указана старая цена.</summary>
    public int DiscountPercent =>
        OldPrice is > 0 && OldPrice > Price
            ? (int)Math.Round((1 - Price / OldPrice.Value) * 100)
            : 0;

    /// <summary>Разбирает поле Specifications в пары "название — значение".</summary>
    public IEnumerable<KeyValuePair<string, string>> GetSpecifications()
    {
        if (string.IsNullOrWhiteSpace(Specifications))
            yield break;

        foreach (var line in Specifications.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var index = line.IndexOf(':');
            if (index <= 0)
                continue;
            yield return new KeyValuePair<string, string>(
                line[..index].Trim(),
                line[(index + 1)..].Trim());
        }
    }
}

using System.ComponentModel.DataAnnotations;
using TojTech.Web.Common;

namespace TojTech.Web.Models;

/// <summary>Категория товаров (Смартфоны, Ноутбуки и т.д.).</summary>
public class Category
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Введите название")]
    [StringLength(100, ErrorMessage = "Не больше 100 символов")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Имя в адресной строке, например "smartphones".</summary>
    [Required(ErrorMessage = "Введите адрес категории")]
    [StringLength(100, ErrorMessage = "Не больше 100 символов")]
    [RegularExpression(InputRules.Slug, ErrorMessage = "Только латинские буквы, цифры и дефис")]
    public string Slug { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Не больше 500 символов")]
    public string? Description { get; set; }

    /// <summary>Класс иконки Bootstrap Icons, например "bi-phone".</summary>
    [Required(ErrorMessage = "Укажите иконку, например bi-phone")]
    [StringLength(50, ErrorMessage = "Не больше 50 символов")]
    [RegularExpression(InputRules.Icon, ErrorMessage = "Укажите иконку, например bi-phone")]
    public string Icon { get; set; } = "bi-box";

    public List<Product> Products { get; set; } = new();
}

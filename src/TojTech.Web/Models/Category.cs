using System.ComponentModel.DataAnnotations;

namespace TojTech.Web.Models;

/// <summary>Категория товаров (Смартфоны, Ноутбуки и т.д.).</summary>
public class Category
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Имя в адресной строке, например "smartphones".</summary>
    [Required, StringLength(100)]
    public string Slug { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>Класс иконки Bootstrap Icons, например "bi-phone".</summary>
    [StringLength(50)]
    public string Icon { get; set; } = "bi-box";

    public List<Product> Products { get; set; } = new();
}

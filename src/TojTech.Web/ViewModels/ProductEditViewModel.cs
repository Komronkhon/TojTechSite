using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TojTech.Web.ViewModels;

/// <summary>Форма добавления и редактирования товара в админ-панели.</summary>
public class ProductEditViewModel
{
    public int? Id { get; set; }

    /// <summary>Версия товара на момент открытия формы: если его успели купить, сохранение отклоняется.</summary>
    public uint Version { get; set; }

    [Display(Name = "Название на русском")]
    [Required(ErrorMessage = "Введите название товара на русском языке")]
    [StringLength(200, ErrorMessage = "Название не должно быть длиннее 200 символов")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Название на английском")]
    [StringLength(200, ErrorMessage = "Название не должно быть длиннее 200 символов")]
    public string? NameEn { get; set; }

    [Display(Name = "Название на таджикском")]
    [StringLength(200, ErrorMessage = "Название не должно быть длиннее 200 символов")]
    public string? NameTg { get; set; }

    [Display(Name = "Артикул")]
    [Required(ErrorMessage = "Введите артикул")]
    [StringLength(50, ErrorMessage = "Артикул не должен быть длиннее 50 символов")]
    [RegularExpression(@"^[A-Za-z0-9\-]+$", ErrorMessage = "Только латинские буквы, цифры и дефис")]
    public string Sku { get; set; } = string.Empty;

    [Display(Name = "Категория")]
    [Range(1, int.MaxValue, ErrorMessage = "Выберите категорию")]
    public int CategoryId { get; set; }

    [Display(Name = "Бренд")]
    [Range(1, int.MaxValue, ErrorMessage = "Выберите бренд")]
    public int BrandId { get; set; }

    [Display(Name = "Цена, смн")]
    [Range(0.01, 10_000_000, ErrorMessage = "Цена должна быть больше нуля")]
    public decimal Price { get; set; }

    [Display(Name = "Старая цена, смн")]
    [Range(0, 10_000_000, ErrorMessage = "Старая цена не может быть отрицательной")]
    public decimal? OldPrice { get; set; }

    [Display(Name = "Остаток на складе, шт.")]
    [Range(0, 100_000, ErrorMessage = "Остаток не может быть отрицательным")]
    public int Stock { get; set; }

    [Display(Name = "Описание")]
    [StringLength(4000, ErrorMessage = "Текст не должен быть длиннее 4000 символов")]
    public string? Description { get; set; }

    [Display(Name = "Характеристики (каждая с новой строки: «Название: значение»)")]
    [StringLength(4000, ErrorMessage = "Текст не должен быть длиннее 4000 символов")]
    public string? Specifications { get; set; }

    [Display(Name = "Показывать на главной")]
    public bool IsFeatured { get; set; }

    [Display(Name = "Товар активен (виден покупателям)")]
    public bool IsActive { get; set; } = true;

    public string? ImageUrl { get; set; }

    [Display(Name = "Изображение (JPG, PNG, WEBP до 2 МБ)")]
    public IFormFile? Image { get; set; }

    public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> Brands { get; set; } = Enumerable.Empty<SelectListItem>();
}

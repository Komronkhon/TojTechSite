using System.ComponentModel.DataAnnotations;

namespace TojTech.Web.Models;

/// <summary>Производитель техники (Apple, Samsung, Xiaomi ...).</summary>
public class Brand
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Country { get; set; }

    public List<Product> Products { get; set; } = new();
}

using System.ComponentModel.DataAnnotations;

namespace TojTech.Web.Models;

/// <summary>Зарегистрированный пользователь (покупатель или администратор).</summary>
public class User
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>E-mail используется как логин, хранится в нижнем регистре.</summary>
    [Required, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Phone { get; set; }

    /// <summary>Хэш пароля (PBKDF2). Сам пароль нигде не хранится.</summary>
    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Customer;

    public bool IsBlocked { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Order> Orders { get; set; } = new();
}

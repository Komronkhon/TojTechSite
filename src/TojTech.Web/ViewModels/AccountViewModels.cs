using System.ComponentModel.DataAnnotations;

namespace TojTech.Web.ViewModels;

/// <summary>Форма входа.</summary>
public class LoginViewModel
{
    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Введите e-mail")]
    [EmailAddress(ErrorMessage = "Некорректный e-mail")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Введите пароль")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Запомнить меня")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

/// <summary>Форма регистрации.</summary>
public class RegisterViewModel
{
    [Display(Name = "Имя и фамилия")]
    [Required(ErrorMessage = "Введите имя")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Имя должно содержать от 2 до 150 символов")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Введите e-mail")]
    [EmailAddress(ErrorMessage = "Некорректный e-mail")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Телефон")]
    [RegularExpression(@"^\+?[0-9\s\-()]{9,20}$", ErrorMessage = "Введите номер в формате +992 XX XXX XX XX")]
    public string? Phone { get; set; }

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Введите пароль")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Пароль должен содержать не менее 8 символов")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Повторите пароль")]
    [Required(ErrorMessage = "Повторите пароль")]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

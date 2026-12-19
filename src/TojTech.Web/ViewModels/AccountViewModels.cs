using System.ComponentModel.DataAnnotations;
using TojTech.Web.Common;
using static TojTech.Web.Localization.Translator;

namespace TojTech.Web.ViewModels;

/// <summary>Форма входа.</summary>
public class LoginViewModel
{
    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Введите e-mail")]
    [RegularExpression(InputRules.Email, ErrorMessage = "Введите e-mail полностью, например name@example.com")]
    [StringLength(150, ErrorMessage = "E-mail не должен быть длиннее 150 символов")]
    [DataType(DataType.EmailAddress)]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Введите пароль")]
    [StringLength(100, ErrorMessage = "Пароль не должен быть длиннее 100 символов")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Запомнить меня")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

/// <summary>Форма регистрации.</summary>
public class RegisterViewModel : IValidatableObject
{
    [Display(Name = "Имя и фамилия")]
    [Required(ErrorMessage = "Введите имя")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Имя должно содержать от 2 до 150 символов")]
    [RegularExpression(InputRules.PersonName, ErrorMessage = "Имя может содержать только буквы, пробел, дефис и апостроф")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "E-mail")]
    [Required(ErrorMessage = "Введите e-mail")]
    [RegularExpression(InputRules.Email, ErrorMessage = "Введите e-mail полностью, например name@example.com")]
    [StringLength(150, ErrorMessage = "E-mail не должен быть длиннее 150 символов")]
    [DataType(DataType.EmailAddress)]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Телефон")]
    [Required(ErrorMessage = "Укажите номер телефона")]
    [StringLength(30, ErrorMessage = "Введите номер в формате +992(XX)XXX-XX-XX")]
    [RegularExpression(InputRules.Phone, ErrorMessage = "Введите номер в формате +992(XX)XXX-XX-XX")]
    [DataType(DataType.PhoneNumber)]
    public string Phone { get; set; } = string.Empty;

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Введите пароль")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Пароль должен содержать от 8 до 100 символов")]
    [RegularExpression(InputRules.Password, ErrorMessage = "Пароль должен содержать хотя бы одну букву и одну цифру")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Повторите пароль")]
    [Required(ErrorMessage = "Повторите пароль")]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context) =>
        PasswordChecks.Validate(Password, Email, nameof(Password));
}

/// <summary>Форма смены пароля.</summary>
public class ChangePasswordViewModel : IValidatableObject
{
    [Display(Name = "Текущий пароль")]
    [Required(ErrorMessage = "Введите текущий пароль")]
    [StringLength(100, ErrorMessage = "Пароль не должен быть длиннее 100 символов")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Display(Name = "Новый пароль")]
    [Required(ErrorMessage = "Введите новый пароль")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Пароль должен содержать от 8 до 100 символов")]
    [RegularExpression(InputRules.Password, ErrorMessage = "Пароль должен содержать хотя бы одну букву и одну цифру")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Display(Name = "Повторите новый пароль")]
    [Required(ErrorMessage = "Повторите пароль")]
    [Compare(nameof(NewPassword), ErrorMessage = "Пароли не совпадают")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var error in PasswordChecks.Validate(NewPassword, null, nameof(NewPassword)))
            yield return error;
        if (NewPassword == CurrentPassword)
            yield return new ValidationResult(Tr("Новый пароль должен отличаться от текущего."), new[] { nameof(NewPassword) });
    }
}

/// <summary>Проверки пароля, которые нельзя записать атрибутом.</summary>
internal static class PasswordChecks
{
    public static IEnumerable<ValidationResult> Validate(string password, string? email, string field)
    {
        if (InputRules.IsWeakPassword(password))
            yield return new ValidationResult(Tr("Этот пароль слишком простой, его легко подобрать. Придумайте другой."), new[] { field });
        else if (email is not null && email.Split('@')[0].Trim() is { Length: >= 4 } login &&
                 password.Contains(login, StringComparison.OrdinalIgnoreCase))
            yield return new ValidationResult(Tr("Пароль не должен содержать ваш e-mail."), new[] { field });
    }
}

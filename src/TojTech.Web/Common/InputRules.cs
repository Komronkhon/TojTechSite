using System.Text.RegularExpressions;

namespace TojTech.Web.Common;

/// <summary>
/// Правила проверки того, что вводит пользователь. Записаны один раз и используются
/// во всех формах; выражения одинаково работают на сервере (C#) и в браузере (JavaScript).
/// </summary>
public static class InputRules
{
    // Латиница с диакритикой и вся кириллица, включая таджикские ғ, ӣ, қ, ӯ, ҳ, ҷ
    private const string Letters = @"A-Za-z\u00C0-\u024F\u0400-\u04FF";

    /// <summary>Имя: только буквы, между частями — пробел, дефис, апостроф или точка.</summary>
    public const string PersonName = @"^\s*[" + Letters + @"]+(?:[ '’.\-]+[" + Letters + @"]+)*\.?\s*$";

    /// <summary>E-mail с полным доменом: name@example.com (адрес вида a@b не подходит).</summary>
    public const string Email =
        @"^\s*[A-Za-z0-9_%+\-]+(?:\.[A-Za-z0-9_%+\-]+)*@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,}\s*$";

    /// <summary>Номер Таджикистана строго в виде +992(92)123-45-67; девять одинаковых цифр не подходят.</summary>
    public const string Phone =
        @"^\s*(?!\+992\(([0-9])\1\)\1{3}-\1{2}-\1{2}\s*$)\+992\([0-9]{2}\)[0-9]{3}-[0-9]{2}-[0-9]{2}\s*$";

    /// <summary>Подсказка в пустом поле телефона.</summary>
    public const string PhoneExample = "+992(92)123-45-67";

    /// <summary>Пароль: хотя бы одна буква и одна цифра (длина проверяется отдельно).</summary>
    public const string Password = @"^(?=.*[" + Letters + @"])(?=.*[0-9]).*$";

    /// <summary>Адрес: не меньше трёх букв, чтобы не проходили «-----» и «12345».</summary>
    public const string Address = @"^(?:[^" + Letters + @"]*[" + Letters + @"]){3}[\s\S]*$";

    /// <summary>Адрес категории в каталоге: smartphones, smart-tv.</summary>
    public const string Slug = @"^\s*[A-Za-z0-9]+(?:-[A-Za-z0-9]+)*\s*$";

    /// <summary>Класс иконки Bootstrap Icons: bi-phone.</summary>
    public const string Icon = @"^\s*bi-[a-z0-9\-]+\s*$";

    // Самые частые пароли: с них начинают подбор
    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin123", "admin123!", "admin1234", "admin2026", "administrator1", "password1", "password12", "password123",
        "password1!", "passw0rd", "p@ssw0rd", "qwerty12", "qwerty123", "qwerty1234", "qwerty123456", "1qaz2wsx", "1q2w3e4r",
        "1q2w3e4r5t", "q1w2e3r4", "q1w2e3r4t5", "qwe12345", "asd12345", "zxc12345", "abc12345", "abcd1234", "a1234567",
        "a12345678", "aa123456", "aa12345678", "1234567a", "12345678a", "123456789a", "12345qwe", "123456qwe", "123qweasd",
        "iloveyou1", "welcome1", "letmein1", "test1234", "user1234", "parol123", "parol1234", "пароль123", "пароль1234",
        "йцукен123", "tojtech1", "tojtech123", "tojtech2026", "samsung1", "iphone16"
    };

    /// <summary>Пароль легко подобрать: он короткий, из списка частых или почти из одного символа.</summary>
    public static bool IsWeakPassword(string? password) =>
        string.IsNullOrEmpty(password) || password.Length < 8 ||
        CommonPasswords.Contains(password) || password.Distinct().Count() < 4;

    /// <summary>Приводит номер к виду +992(92)123-45-67.</summary>
    public static string NormalizePhone(string phone)
    {
        var digits = Regex.Replace(phone, "[^0-9]", "");
        if (digits.Length < 9) return phone.Trim();
        var d = digits[^9..];
        return $"+992({d[..2]}){d[2..5]}-{d[5..7]}-{d[7..]}";
    }
}

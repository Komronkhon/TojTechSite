using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TojTech.Web.Localization;

/// <summary>
/// Перевод интерфейса на русский, английский и таджикский языки.
/// Ключ перевода — исходная русская фраза, поэтому без перевода показывается русский текст.
/// Переводы лежат в файлах Localization/*.json в виде { "Русская фраза": { "en": "...", "tg": "..." } }.
/// </summary>
public static class Translator
{
    public const string DefaultLanguage = "ru";
    public const string CookieName = "TojTech.Lang";

    /// <summary>Языки сайта: код и подпись в переключателе.</summary>
    public static readonly IReadOnlyList<(string Code, string Label, string Name)> Languages = new[]
    {
        ("ru", "RU", "Русский"),
        ("tg", "TJ", "Тоҷикӣ"),
        ("en", "EN", "English")
    };

    private static readonly AsyncLocal<string?> CurrentLanguage = new();
    private static Dictionary<string, Dictionary<string, string>> _ui = new(StringComparer.Ordinal);
    private static Dictionary<string, Dictionary<string, string>> _content = new(StringComparer.Ordinal);

    /// <summary>Язык текущего запроса (ru, en или tg).</summary>
    public static string Lang
    {
        get => CurrentLanguage.Value ?? DefaultLanguage;
        set => CurrentLanguage.Value = Normalize(value);
    }

    /// <summary>Приводит код языка к одному из поддерживаемых; иначе — русский.</summary>
    public static string Normalize(string? code)
    {
        var c = (code ?? "").Trim().ToLowerInvariant();
        if (c == "tj") c = "tg";
        return Languages.Any(l => l.Code == c) ? c : DefaultLanguage;
    }

    /// <summary>
    /// Загружает переводы (вызывается один раз при запуске): ui.json — интерфейс сайта,
    /// content.json — данные каталога (категории, описания и характеристики товаров, города).
    /// </summary>
    public static void Load(string folder)
    {
        _ui = Read(Path.Combine(folder, "ui.json"));
        _content = Read(Path.Combine(folder, "content.json"));
    }

    private static Dictionary<string, Dictionary<string, string>> Read(string file) =>
        File.Exists(file)
            ? new(JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(file)) ?? new(),
                  StringComparer.Ordinal)
            : new(StringComparer.Ordinal);

    /// <summary>Перевод фразы интерфейса; {0}, {1} заменяются аргументами.</summary>
    public static string Tr(string key, params object?[] args)
    {
        var text = Lookup(_ui, key) ?? key;
        return args.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, args);
    }

    /// <summary>
    /// Перевод данных из базы (названия категорий, описания и характеристики товаров).
    /// Текст, для которого нет перевода (например, добавленный администратором), выводится как есть.
    /// </summary>
    public static string TrContent(string? text)
    {
        if (string.IsNullOrEmpty(text) || Lang == DefaultLanguage) return text ?? "";
        var found = Lookup(_content, text) ?? Lookup(_ui, text);
        if (found is not null) return found;

        // Строка характеристики «Название: значение» — переводим обе части отдельно
        var colon = text.IndexOf(':');
        if (colon > 0 && colon < text.Length - 1)
        {
            var name = text[..colon].Trim();
            var value = text[(colon + 1)..].Trim();
            return $"{TrContent(name)}: {TrContent(value)}";
        }
        return Lang == "en" ? Units(text) : text;
    }

    /// <summary>Единицы измерения в названиях товаров для английского языка («256 ГБ» → «256 GB»).</summary>
    private static string Units(string text)
    {
        foreach (var (ru, en) in UnitsEn)
            text = Regex.Replace(text, $@"(?<=\d)(\s?){ru}(?![А-Яа-яЁё])", $"$1{en}");
        return text;
    }

    private static readonly (string Ru, string En)[] UnitsEn =
    {
        ("ГБ", "GB"), ("ТБ", "TB"), ("Гц", "Hz"), ("мм", "mm"), ("кг", "kg"), ("Мп", "MP"),
        ("мА·ч", "mAh"), ("Вт", "W"), ("Па", "Pa"), ("л", "L"), ("ч", "h"), ("шт\\.", "pcs")
    };

    private static string? Lookup(Dictionary<string, Dictionary<string, string>> texts, string key)
    {
        if (Lang == DefaultLanguage) return null;
        return texts.TryGetValue(key, out var byLang) && byLang.TryGetValue(Lang, out var value) && !string.IsNullOrEmpty(value)
            ? value
            : null;
    }
}

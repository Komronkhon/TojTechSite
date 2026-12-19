using Microsoft.Extensions.Localization;

namespace TojTech.Web.Localization;

/// <summary>
/// Переводит подписи полей и сообщения проверки из атрибутов [Display] и [Required] и т. п.
/// через тот же словарь, что и страницы сайта.
/// </summary>
public sealed class TranslatorStringLocalizer : IStringLocalizer
{
    public LocalizedString this[string name] => new(name, Translator.Tr(name));

    public LocalizedString this[string name, params object[] arguments] =>
        new(name, Translator.Tr(name, arguments));

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
}

public sealed class TranslatorStringLocalizerFactory : IStringLocalizerFactory
{
    private static readonly TranslatorStringLocalizer Instance = new();
    public IStringLocalizer Create(Type resourceSource) => Instance;
    public IStringLocalizer Create(string baseName, string location) => Instance;
}

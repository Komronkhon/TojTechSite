namespace TojTech.Web.Services.Email;

/// <summary>
/// Настройки почты магазина из раздела "Email".
/// Provider: "brevo" — HTTPS-сервис Brevo (работает и на бесплатном Render, где обычная почта по SMTP закрыта),
/// "smtp" — любой почтовый сервер, например Gmail; "file" — письма сохраняются в папку (для проверки);
/// пусто — письма не отправляются.
/// </summary>
public class EmailSettings
{
    public const string SectionName = "Email";

    public string? Provider { get; set; }

    /// <summary>Адрес магазина, от имени которого уходят письма.</summary>
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "TojTech";

    public string? BrevoApiKey { get; set; }
    public string BrevoBaseUrl { get; set; } = "https://api.brevo.com";

    public string? SmtpHost { get; set; }
    public int SmtpPort { get; set; } = 587;
    public string? SmtpUser { get; set; }
    public string? SmtpPassword { get; set; }

    /// <summary>Папка для писем при Provider = "file".</summary>
    public string FileFolder { get; set; } = "App_Data/mail";

    public bool Enabled => !string.IsNullOrWhiteSpace(Provider);
}

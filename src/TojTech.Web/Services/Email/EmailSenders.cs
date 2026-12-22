using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace TojTech.Web.Services.Email;

/// <summary>Готовое письмо одному получателю.</summary>
public record EmailMessage(string ToEmail, string ToName, string Subject, string Html, string Text);

/// <summary>Отправка письма. Реализация выбирается настройкой Email:Provider.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

/// <summary>Brevo: письмо отправляется запросом HTTPS, поэтому порты почты на хостинге не нужны.</summary>
public class BrevoEmailSender : IEmailSender
{
    private readonly HttpClient _http;
    private readonly EmailSettings _settings;

    public BrevoEmailSender(HttpClient http, IOptions<EmailSettings> settings)
    {
        _http = http;
        _settings = settings.Value;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _settings.BrevoBaseUrl.TrimEnd('/') + "/v3/smtp/email")
        {
            // Тело собирается целиком, с заголовком Content-Length
            Content = new StringContent(JsonSerializer.Serialize(new
            {
                sender = new { email = _settings.FromEmail, name = _settings.FromName },
                to = new[] { new { email = message.ToEmail, name = message.ToName } },
                subject = message.Subject,
                htmlContent = message.Html,
                textContent = message.Text
            }), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("api-key", _settings.BrevoApiKey);
        request.Headers.Accept.ParseAdd("application/json");

        using var response = await _http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Brevo ответил {(int)response.StatusCode}: {body[..Math.Min(body.Length, 300)]}");
        }
    }
}

/// <summary>Обычная почта по SMTP (например, smtp.gmail.com, порт 587, пароль приложения).</summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;

    public SmtpEmailSender(IOptions<EmailSettings> settings) => _settings = settings.Value;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var mail = new MailMessage
        {
            From = new MailAddress(_settings.FromEmail, _settings.FromName),
            Subject = message.Subject,
            Body = message.Text
        };
        mail.To.Add(new MailAddress(message.ToEmail, message.ToName));
        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(message.Html, null, "text/html"));

        using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_settings.SmtpUser ?? _settings.FromEmail, _settings.SmtpPassword)
        };
        await client.SendMailAsync(mail, cancellationToken);
    }
}

/// <summary>Письмо сохраняется в папку файлом .html — удобно проверить без почтового сервера.</summary>
public class FileEmailSender : IEmailSender
{
    private readonly string _folder;

    public FileEmailSender(IOptions<EmailSettings> settings, IWebHostEnvironment environment) =>
        _folder = Path.Combine(environment.ContentRootPath, settings.Value.FileFolder);

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_folder);
        var name = $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}"[..28] + ".html";
        var header = $"<!-- Кому: {WebUtility.HtmlEncode(message.ToEmail)} | Тема: {WebUtility.HtmlEncode(message.Subject)} -->\n";
        await File.WriteAllTextAsync(Path.Combine(_folder, name), header + message.Html, cancellationToken);
    }
}

using System.Threading.Channels;

namespace TojTech.Web.Services.Email;

/// <summary>
/// Очередь писем. Покупатель не ждёт отправки: письмо уходит в фоне, а если почта
/// недоступна, заказ всё равно оформлен — ошибка только записывается в журнал.
/// </summary>
public class EmailQueue
{
    private readonly Channel<EmailMessage> _channel =
        Channel.CreateBounded<EmailMessage>(new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest });

    public void Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}

/// <summary>Фоновая служба: берёт письма из очереди и отправляет, при сбое — ещё две попытки.</summary>
public class EmailBackgroundService : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IServiceProvider _services;
    private readonly ILogger<EmailBackgroundService> _logger;

    public EmailBackgroundService(EmailQueue queue, IServiceProvider services, ILogger<EmailBackgroundService> logger)
    {
        _queue = queue;
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _queue.ReadAllAsync(stoppingToken))
        {
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    using var scope = _services.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<IEmailSender>().SendAsync(message, stoppingToken);
                    _logger.LogInformation("Письмо «{Subject}» отправлено на {Email}", message.Subject, message.ToEmail);
                    break;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Не удалось отправить письмо на {Email}, попытка {Attempt} из 3", message.ToEmail, attempt);
                    if (attempt < 3)
                        await Task.Delay(TimeSpan.FromSeconds(attempt * 10), stoppingToken);
                }
            }
        }
    }
}

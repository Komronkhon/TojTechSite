using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;

namespace TojTech.Web.Security;

/// <summary>Защита сайта: лимиты запросов, заголовки безопасности, проверка входных данных.</summary>
public static class SecurityExtensions
{
    /// <summary>Политика для входа, регистрации и смены пароля.</summary>
    public const string AuthPolicy = "auth";

    private const long MaxBodyBytes = 5 * 1024 * 1024;
    private const string NonceKey = "CspNonce";

    public static IServiceCollection AddSiteSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<LoginThrottle>();

        var authLimit = configuration.GetValue("RateLimit:AuthPer5Minutes", 40);
        var totalLimit = configuration.GetValue("RateLimit:RequestsPerMinute", 600);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                // Страница с текстом ошибки показывается всегда, иначе вместо неё был бы пустой экран
                context.Request.Path.StartsWithSegments("/status")
                    ? RateLimitPartition.GetNoLimiter("status")
                    : RateLimitPartition.GetFixedWindowLimiter(context.ClientIp(),
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = totalLimit, Window = TimeSpan.FromMinutes(1) }));
            options.AddPolicy(AuthPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(context.ClientIp(),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = authLimit, Window = TimeSpan.FromMinutes(5) }));
        });

        // Сайт принимает только небольшие формы и одну картинку до 2 МБ
        services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = MaxBodyBytes);
        return services;
    }

    public static void ConfigureLimits(this WebApplicationBuilder builder) =>
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;
            options.Limits.MaxRequestBodySize = MaxBodyBytes;
        });

    private static readonly bool OnRender =
        string.Equals(Environment.GetEnvironmentVariable("RENDER"), "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Адрес посетителя. На Render запросы идут через Cloudflare, который сам записывает
    /// настоящий адрес в CF-Connecting-IP; на других серверах этому заголовку верить нельзя.
    /// </summary>
    public static string ClientIp(this HttpContext context)
    {
        if (OnRender && context.Request.Headers["CF-Connecting-IP"].ToString() is { Length: > 0 and <= 45 } ip)
            return ip;
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    /// <summary>Одноразовый код: браузер выполнит только те скрипты, у которых он указан.</summary>
    public static string CspNonce(this HttpContext context)
    {
        if (context.Items[NonceKey] is string nonce) return nonce;
        nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        context.Items[NonceKey] = nonce;
        return nonce;
    }

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        var nonce = context.CspNonce();
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["Content-Security-Policy"] =
                $"default-src 'self'; script-src 'nonce-{nonce}'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; " +
                "font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            return Task.CompletedTask;
        });
        return next(context);
    });

    /// <summary>
    /// Отклоняет запросы с нулевым байтом (%00): PostgreSQL не хранит его в тексте,
    /// и раньше такой запрос приводил к ошибке 500.
    /// </summary>
    public static IApplicationBuilder UseInputGuard(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var request = context.Request;
        var bad = request.Path.Value?.Contains('\0') == true ||
                  request.Query.Any(q => HasNull(q.Key) || q.Value.Any(HasNull));

        if (!bad && request.HasFormContentType)
        {
            try
            {
                var form = await request.ReadFormAsync(context.RequestAborted);
                bad = form.Any(f => HasNull(f.Key) || f.Value.Any(HasNull));
            }
            catch (Exception ex) when (ex is InvalidDataException or BadHttpRequestException)
            {
                context.Response.StatusCode = (ex as BadHttpRequestException)?.StatusCode ?? StatusCodes.Status400BadRequest;
                return;
            }
        }

        if (bad)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        await next(context);
    });

    private static bool HasNull(string? value) => value?.Contains('\0') == true;
}

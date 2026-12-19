using Microsoft.Extensions.Caching.Memory;

namespace TojTech.Web.Security;

/// <summary>
/// Защита от подбора пароля: после нескольких неверных попыток вход в эту учётную запись
/// с этого адреса закрывается на 15 минут. Владелец с другого адреса войти может,
/// поэтому заблокировать чужой аккаунт таким способом нельзя.
/// </summary>
public sealed class LoginThrottle : IDisposable
{
    public const int MaxAttempts = 5;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private sealed class Counter { public int Value; }
    private readonly MemoryCache _attempts = new(new MemoryCacheOptions());

    /// <summary>Учитывает попытку. false — попытки исчерпаны, пароль проверять нельзя.</summary>
    public bool TryBegin(string account, string ip)
    {
        Counter counter;
        lock (_attempts)
        {
            counter = _attempts.GetOrCreate(Key(account, ip), entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = Window;
                return new Counter();
            })!;
        }
        // Считаем до проверки пароля, чтобы лимит нельзя было обойти одновременными запросами
        return Interlocked.Increment(ref counter.Value) <= MaxAttempts;
    }

    /// <summary>Пароль верный — счётчик обнуляется.</summary>
    public void Reset(string account, string ip) => _attempts.Remove(Key(account, ip));

    private static string Key(string account, string ip) => $"{account.Trim().ToLowerInvariant()}|{ip}";

    public void Dispose() => _attempts.Dispose();
}

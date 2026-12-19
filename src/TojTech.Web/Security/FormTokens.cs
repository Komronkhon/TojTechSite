using Microsoft.Extensions.Caching.Memory;

namespace TojTech.Web.Security;

/// <summary>
/// Одноразовые метки форм. Если покупатель нажал «Подтвердить заказ» дважды, второй запрос
/// придёт с той же меткой и второй заказ не создаст.
/// </summary>
public sealed class FormTokens : IDisposable
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(2);
    private readonly MemoryCache _used = new(new MemoryCacheOptions());

    /// <summary>true — метка использована впервые.</summary>
    public bool TryUse(int userId, string token)
    {
        lock (_used)
        {
            var key = Key(userId, token);
            if (_used.TryGetValue(key, out _)) return false;
            _used.Set(key, true, Lifetime);
            return true;
        }
    }

    /// <summary>Заказ не создан — ту же форму можно отправить ещё раз.</summary>
    public void Release(int userId, string token) => _used.Remove(Key(userId, token));

    private static string Key(int userId, string token) => $"{userId}|{token}";

    public void Dispose() => _used.Dispose();
}

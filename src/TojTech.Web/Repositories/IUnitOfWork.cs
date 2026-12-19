namespace TojTech.Web.Repositories;

/// <summary>
/// Единица работы: все изменения, сделанные через репозитории за один запрос,
/// сохраняются в базу одним вызовом — то есть в одной транзакции.
/// </summary>
public interface IUnitOfWork
{
    /// <exception cref="Common.ConcurrencyException">
    /// Если те же строки параллельно изменил другой запрос.
    /// </exception>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

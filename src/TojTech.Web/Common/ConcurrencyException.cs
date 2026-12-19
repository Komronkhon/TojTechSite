namespace TojTech.Web.Common;

/// <summary>
/// Данные изменились, пока мы с ними работали (например, двое покупателей
/// одновременно купили последний товар). Операцию нужно повторить.
/// </summary>
public class ConcurrencyException : Exception
{
    public ConcurrencyException(string message, Exception? inner = null) : base(message, inner) { }
}

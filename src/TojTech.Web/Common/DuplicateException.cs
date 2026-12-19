namespace TojTech.Web.Common;

/// <summary>Запись с таким уникальным значением (e-mail, артикул, адрес) уже есть в базе.</summary>
public class DuplicateException : Exception
{
    public DuplicateException(string message, Exception? inner = null) : base(message, inner) { }
}

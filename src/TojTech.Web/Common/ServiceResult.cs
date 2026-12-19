namespace TojTech.Web.Common;

/// <summary>Результат операции сервиса: успех или список понятных пользователю ошибок.</summary>
public class ServiceResult
{
    public bool Succeeded { get; protected init; }
    public IReadOnlyList<string> Errors { get; protected init; } = Array.Empty<string>();

    public static ServiceResult Success() => new() { Succeeded = true };
    public static ServiceResult Failure(params string[] errors) => new() { Succeeded = false, Errors = errors };
}

/// <summary>Результат операции, возвращающей значение.</summary>
public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; private init; }

    public static ServiceResult<T> Success(T value) => new() { Succeeded = true, Value = value };
    public static new ServiceResult<T> Failure(params string[] errors) => new() { Succeeded = false, Errors = errors };
}

namespace ShopLite.Application.Common;

/// <summary>
/// Универсальный результат выполнения операции.
/// Нужен, чтобы сервисы могли возвращать не только данные,
/// но и информацию об ошибке без постоянного выбрасывания исключений.
/// </summary>
public class OperationResult<T>
{
    public bool Success { get; }

    public T? Value { get; }

    public string? ErrorMessage { get; }

    public int? ErrorCode { get; }

    private OperationResult(
        bool success,
        T? value,
        string? errorMessage,
        int? errorCode)
    {
        Success = success;
        Value = value;
        ErrorMessage = errorMessage;
        ErrorCode = errorCode;
    }

    public static OperationResult<T> Ok(T value)
    {
        return new OperationResult<T>(
            success: true,
            value: value,
            errorMessage: null,
            errorCode: null);
    }

    public static OperationResult<T> Fail(string errorMessage, int? errorCode = null)
    {
        return new OperationResult<T>(
            success: false,
            value: default,
            errorMessage: errorMessage,
            errorCode: errorCode);
    }
}
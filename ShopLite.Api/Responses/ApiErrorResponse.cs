namespace ShopLite.Responses;

/// <summary>
/// Единый формат ошибки, который REST API возвращает клиенту.
/// </summary>
public class ApiErrorResponse
{
    /// <summary>
    /// Текст ошибки.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Дополнительные детали ошибки.
    /// Например, техническое описание для режима разработки.
    /// </summary>
    public string? Details { get; set; }

    public ApiErrorResponse()
    {
    }

    public ApiErrorResponse(string message, string? details = null)
    {
        Message = message;
        Details = details;
    }
}
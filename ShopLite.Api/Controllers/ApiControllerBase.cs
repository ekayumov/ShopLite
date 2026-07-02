using Microsoft.AspNetCore.Mvc;
using ShopLite.Responses;

namespace ShopLite.Controllers;

/// <summary>
/// Базовый контроллер для REST API.
/// Содержит общую логику преобразования ошибок приложения в HTTP-ответы.
/// </summary>
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult ToErrorResult(int? errorCode, string? message)
    {
        var response = new ApiErrorResponse(
            message ?? "Ошибка выполнения операции.");

        return errorCode switch
        {
            400 => BadRequest(response),
            401 => Unauthorized(response),
            403 => StatusCode(StatusCodes.Status403Forbidden, response),
            404 => NotFound(response),
            409 => Conflict(response),
            _ => BadRequest(response)
        };
    }
}
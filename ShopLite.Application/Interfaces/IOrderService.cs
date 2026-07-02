using ShopLite.Application.Common;
using ShopLite.Application.DTOs.Orders;

namespace ShopLite.Application.Interfaces;

/// <summary>
/// Сервис для работы с заказами.
/// </summary>
public interface IOrderService
{
    Task<IReadOnlyList<OrderResponseDto>> GetOrdersAsync(
        CancellationToken cancellationToken);

    Task<OrderResponseDto?> GetOrderByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<OperationResult<OrderResponseDto>> CreateOrderAsync(
        CreateOrderRequestDto request,
        CancellationToken cancellationToken);

    Task<OperationResult<OrderResponseDto>> UpdateOrderStatusAsync(
        Guid id,
        UpdateOrderStatusRequestDto request,
        CancellationToken cancellationToken);

    Task<OperationResult<bool>> DeleteOrderAsync(
        Guid id,
        CancellationToken cancellationToken);
}
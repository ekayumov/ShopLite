using ShopLite.Domain.Enums;

namespace ShopLite.Application.DTOs.Orders;

/// <summary>
/// DTO для изменения статуса заказа.
/// </summary>
public class UpdateOrderStatusRequestDto
{
    public OrderStatus Status { get; set; }
}
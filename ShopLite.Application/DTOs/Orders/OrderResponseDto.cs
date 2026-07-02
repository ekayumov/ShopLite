using ShopLite.Domain.Enums;

namespace ShopLite.Application.DTOs.Orders;

/// <summary>
/// DTO заказа для ответа API.
/// </summary>
public class OrderResponseDto
{
    public Guid Id { get; set; }

    public string CustomerEmail { get; set; } = string.Empty;

    public OrderStatus Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public decimal TotalAmount { get; set; }

    public List<OrderItemResponseDto> Items { get; set; } = new();
}
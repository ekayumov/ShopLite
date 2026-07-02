namespace ShopLite.Application.DTOs.Orders;

/// <summary>
/// DTO для создания заказа.
/// </summary>
public class CreateOrderRequestDto
{
    public string CustomerEmail { get; set; } = string.Empty;

    public List<CreateOrderItemRequestDto> Items { get; set; } = new();
}
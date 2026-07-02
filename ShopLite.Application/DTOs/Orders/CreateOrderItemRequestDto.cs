namespace ShopLite.Application.DTOs.Orders;

/// <summary>
/// DTO позиции товара при создании заказа.
/// </summary>
public class CreateOrderItemRequestDto
{
    public Guid ProductId { get; set; }

    public int Quantity { get; set; }
}
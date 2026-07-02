namespace ShopLite.Application.DTOs.Orders;

/// <summary>
/// DTO позиции заказа для ответа API.
/// </summary>
public class OrderItemResponseDto
{
    public Guid Id { get; set; }

    public Guid ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string ProductArticle { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TotalPrice { get; set; }
}
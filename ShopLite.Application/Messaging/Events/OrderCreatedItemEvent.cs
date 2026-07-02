namespace ShopLite.Application.Messaging.Events;

/// <summary>
/// Позиция товара внутри события создания заказа.
/// </summary>
public class OrderCreatedItemEvent
{
    public Guid ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string ProductArticle { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TotalPrice { get; set; }
}
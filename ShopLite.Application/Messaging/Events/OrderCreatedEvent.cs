namespace ShopLite.Application.Messaging.Events;

/// <summary>
/// Событие: заказ создан.
/// Это факт, который уже произошёл в системе.
/// </summary>
public class OrderCreatedEvent
{
    public Guid OrderId { get; set; }

    public string CustomerEmail { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public List<OrderCreatedItemEvent> Items { get; set; } = new();
}
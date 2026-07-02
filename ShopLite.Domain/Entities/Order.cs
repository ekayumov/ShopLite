using ShopLite.Domain.Enums;

namespace ShopLite.Domain.Entities;

/// <summary>
/// Заказ покупателя.
/// </summary>
public class Order
{
    /// <summary>
    /// Уникальный идентификатор заказа.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Email покупателя.
    /// Для учебного проекта пока используем email вместо полноценной сущности пользователя.
    /// </summary>
    public string CustomerEmail { get; set; } = string.Empty;

    /// <summary>
    /// Статус заказа.
    /// </summary>
    public OrderStatus Status { get; set; } = OrderStatus.Draft;

    /// <summary>
    /// Дата создания заказа в UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Позиции заказа.
    /// </summary>
    public List<OrderItem> Items { get; set; } = new();

    /// <summary>
    /// Общая сумма заказа.
    /// </summary>
    public decimal TotalAmount => Items.Sum(x => x.TotalPrice);
}
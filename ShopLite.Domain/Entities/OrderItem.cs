namespace ShopLite.Domain.Entities;

/// <summary>
/// Позиция заказа.
/// </summary>
public class OrderItem
{
    /// <summary>
    /// Уникальный идентификатор позиции заказа.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Идентификатор заказа.
    /// </summary>
    public Guid OrderId { get; set; }

    /// <summary>
    /// Заказ, к которому относится позиция.
    /// </summary>
    public Order Order { get; set; } = null!;

    /// <summary>
    /// Идентификатор товара.
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// Товар в заказе.
    /// </summary>
    public Product Product { get; set; } = null!;

    /// <summary>
    /// Количество товара.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Цена единицы товара на момент создания заказа.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Общая сумма по позиции.
    /// </summary>
    public decimal TotalPrice => Quantity * UnitPrice;
}
namespace ShopLite.Domain.Enums;

/// <summary>
/// Статус заказа в системе.
/// </summary>
public enum OrderStatus
{
    /// <summary>
    /// Черновик. Заказ создан, но ещё не подтверждён.
    /// </summary>
    Draft = 0,

    /// <summary>
    /// Заказ создан и ожидает оплаты или обработки.
    /// </summary>
    Created = 1,

    /// <summary>
    /// Заказ оплачен.
    /// </summary>
    Paid = 2,

    /// <summary>
    /// Заказ передан в доставку.
    /// </summary>
    Shipped = 3,

    /// <summary>
    /// Заказ завершён.
    /// </summary>
    Completed = 4,

    /// <summary>
    /// Заказ отменён.
    /// </summary>
    Cancelled = 5
}
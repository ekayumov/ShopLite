namespace ShopLite.Domain.Entities;

/// <summary>
/// Товар интернет-магазина.
/// </summary>
public class Product
{
    /// <summary>
    /// Уникальный идентификатор товара.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Название товара.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Артикул товара.
    /// Должен быть уникальным.
    /// </summary>
    public string Article { get; set; } = string.Empty;

    /// <summary>
    /// Описание товара.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Цена товара.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Остаток на складе.
    /// </summary>
    public int StockQuantity { get; set; }

    /// <summary>
    /// Активен ли товар для продажи.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Дата создания товара в UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Идентификатор категории.
    /// </summary>
    public Guid CategoryId { get; set; }

    /// <summary>
    /// Категория товара.
    /// </summary>
    public Category Category { get; set; } = null!;
}
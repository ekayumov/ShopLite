namespace ShopLite.Domain.Entities;

/// <summary>
/// Категория товара.
/// Например: краски, грунтовки, масла, герметики.
/// </summary>
public class Category
{
    /// <summary>
    /// Уникальный идентификатор категории.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Название категории.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Описание категории.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Активна ли категория для отображения.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Дата создания категории в UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Товары, относящиеся к этой категории.
    /// </summary>
    public List<Product> Products { get; set; } = new();
}
namespace ShopLite.Application.DTOs.Products;

/// <summary>
/// DTO для создания товара.
/// </summary>
public class CreateProductRequestDto
{
    public string Name { get; set; } = string.Empty;

    public string Article { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int StockQuantity { get; set; }

    public Guid CategoryId { get; set; }
}
namespace ShopLite.Application.DTOs.Products;

/// <summary>
/// Параметры фильтрации, сортировки и пагинации списка товаров.
/// Эта модель будет заполняться из query string.
/// </summary>
public class ProductListQuery
{
    public Guid? CategoryId { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public bool? OnlyInStock { get; set; }

    public bool? IsActive { get; set; }

    public string? Search { get; set; }

    public string? SortBy { get; set; }

    public string? SortDirection { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
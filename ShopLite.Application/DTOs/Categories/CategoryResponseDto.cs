namespace ShopLite.Application.DTOs.Categories;

/// <summary>
/// DTO категории для ответа API.
/// </summary>
public class CategoryResponseDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}